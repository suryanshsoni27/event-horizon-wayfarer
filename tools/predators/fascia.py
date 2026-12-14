"""Bake a single connected dermis in a load-bearing pose. +Y is up, +Z faces prey.

Every limb has a shoulder, elbow, wrist and flexing toe. The separate keratin
layers come from the checked-in WFB2 sculpts. Only the opening layer is flesh.
"""

from pathlib import Path
import argparse
import gzip
import struct
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from scipy.ndimage import map_coordinates
from scipy.spatial.transform import Rotation
from fast_simplification import simplify
import anatomy
from bake import Species, DEST
from sculpt import Clay, Part, vertex_normals, unit, clamp, shadow_bake
from verify import FORMAT

ROOT = Path(__file__).resolve().parent
DT = np.dtype(FORMAT.descr + [("joint", "u1", 4), ("weight", "u1", 4), ("delta", "<f2", 4)])
assert DT.itemsize == 48


def smooth(v):
    v = clamp(v)
    return v * v * (3 - 2 * v)


def scaled_trunk(s, air):
    if not s.large:
        return np.ones(3)
    if air:
        return np.array(
            [0.91, 0.91, 1.09] if s.grove else [1.06, 0.84, 1.03] if s.dune else [0.87, 0.886, 1.15]
        )
    return np.array(
        [1.12, 1.10, 1.05] if s.grove else [1.17, 0.91, 1.16] if s.dune else [1.12, 1.17, 1.04]
    )


def rest_chains(s, air):
    """Solve the game's two-segment chain in its neutral stance, in rib space."""
    pairs = 2 if air or s.ice else (4 if s.role == 0 else 3) if s.dune else 2 if s.role == 0 else 3
    for row, z in enumerate(np.linspace(0.62, -0.76, pairs)):
        mass = 1.0
        if s.large:
            mass = (
                (0.91 if row == 0 else 1.03)
                if air
                else (1.33 if s.ice else 1.18) if row == 0 else 0.98
            )
        for side in (-1, 1):
            shoulder = np.array([side * (0.67 if s.dune else 0.54 if s.ice else 0.53), 0, z])
            sole = np.array([side * (1.30 if s.dune else 1.07), -1.08, z + 0.12])
            axis = unit(sole - shoulder)
            pole = np.array([side, 0.15, 0.12])
            normal = unit(pole - axis * np.dot(axis, pole))
            length = np.linalg.norm(sole - shoulder)
            along = (0.72**2 - 0.83**2 + length**2) / (2 * length)
            elbow = shoulder + axis * along + normal * np.sqrt(0.72**2 - along**2)
            ball = sole + np.array([0, 0.035, 0.113])
            yield np.array([shoulder, elbow, sole, ball]), mass


def axes(chain):
    for j, p in enumerate(chain):
        q = Rotation.identity()
        if j < 2:
            d = unit(chain[j + 1] - p)
            q = Rotation.from_quat(unit(np.r_[np.cross([0, -1, 0], d), 1 - d[1]]))
        yield p, q


def radius(s, mass):
    return (0.214 if s.ice else 0.168 if s.dune else 0.181) * (1.14 if s.large else 0.792) * mass


def anatomy_volume(s, air, chains):
    pitch = 0.019 if s.large else 0.0215
    clay = Clay((-2.05, -1.49, -1.9), (2.05, 1.18, 1.56), pitch)
    x, y, z = clay.x, clay.y, clay.z
    scale = scaled_trunk(s, air)
    clay.x, clay.y, clay.z = x / scale[0], y / scale[1], z / scale[2]
    w = (0.836 if s.dune else 0.67 if s.ice else 0.631) * (1.14 if s.large else 1)
    h = (0.421 if s.dune else 0.627 if s.ice else 0.478) * (1.13 if s.large else 1)
    anatomy.trunk(clay, w, h)
    clay.x, clay.y, clay.z = x, y, z
    trunk = clay.d.copy() * min(scale)
    clay.d = trunk.copy()
    # Mirror a whole anatomical chain at a time. Work in tight bounds so each
    # tendon does not require evaluating the entire body volume.
    for index, (chain, mass) in enumerate(chains[1::2]):
        shoulder, elbow, sole, ball = chain
        r = radius(s, mass)
        toe = (1.09 if s.ice else 0.926) * (1 if s.large else 0.763)

        def ellipse(center, dims, k, rotation=None):
            lo = center - max(dims) - 0.1
            hi = center + max(dims) + 0.1
            iz = slice(
                max(0, int((lo[2] - clay.lo[2]) / pitch)), int((hi[2] - clay.lo[2]) / pitch) + 2
            )
            iy = slice(
                max(0, int((lo[1] - clay.lo[1]) / pitch)), int((hi[1] - clay.lo[1]) / pitch) + 2
            )
            delta = (x - center[0], y[:, iy] - center[1], z[:, :, iz] - center[2])
            if rotation is None:
                distance = sum((e / a) ** 2 for e, a in zip(delta, dims))
            else:
                distance = sum(
                    (sum(row[i] * delta[i] for i in range(3)) / a) ** 2
                    for row, a in zip(rotation.as_matrix().T, dims)
                )
            val = (np.sqrt(distance) - 1) * min(dims)
            old = clay.d[:, iy, iz]
            old[:] = np.minimum(old, val) - np.maximum(k - abs(old - val), 0) ** 2 * (0.25 / k)

        # Scapula over the chest, triceps and a sling underneath the shoulder.
        ellipse(
            shoulder + np.array([0.055, 0.00, -0.025]), [r * 1.14, r * 1.14, r * 1.09], r * 0.49
        )
        for j, (base, q) in enumerate(list(axes(chain))[:2]):
            length = 0.72 if j == 0 else 0.83
            sign = 1 if j == 0 else -1

            def belly(offset, dims, soft):
                ellipse(base + q.apply(offset), dims, soft, q)

            belly(
                [0, -length * 0.463, sign * r * 0.12], [r * 0.89, length * 0.63, r * 0.983], r * 0.3
            )
            belly(
                [0, -length * 0.29, sign * r * 0.39], [r * 0.81, length * 0.405, r * 0.78], r * 0.26
            )
            # Twin extensor cords approaching each joint, plus a deeper flexor.
            for flank in (-1, 1):
                belly(
                    [flank * r * 0.44, -length * 0.55, r * 0.525],
                    [r * 0.257, length * 0.438, r * 0.32],
                    r * 0.145,
                )
            belly([0, -length * 0.72, -r * 0.295], [r * 0.623, length * 0.369, r * 0.625], r * 0.21)
            ellipse(chain[j + 1], [r * 0.729, r * 0.74, r * 0.747], r * 0.32)
        ellipse(
            sole + np.array([0, 0.043, 0.077]),
            [0.209 * mass * toe, 0.111 * toe, 0.229 * toe],
            0.064,
        )
        for digit in (-1, 0, 1):
            end = 0.396 - 0.056 * abs(digit)
            for t in (0.32, 0.76):
                at = (
                    sole
                    + np.array([digit * (0.092 + 0.099 * t) * mass, 0.041, 0.09 + (end - 0.09) * t])
                    * toe
                )
                ellipse(
                    at,
                    [0.089 * mass * toe, 0.096 * toe, (0.147 if not digit else 0.119) * toe],
                    0.027,
                )
        # Tension lines around the elbow and the creases behind the wrist.
        for pivot, freq, amp in ((elbow, 67, 0.0053), (sole, 91, 0.0037)):
            t = (x - pivot[0]) ** 2 + (y - pivot[1]) ** 2 + (z - pivot[2]) ** 2
            clay.d += amp * np.cos(freq * (y - pivot[1]) + 5 * x + 4 * z) * np.exp(-t / (r * r))
    return clay, trunk


def painted(s, p):
    x, y, z = p.T
    flank = smooth((abs(x) - 0.45) / 0.60)
    ventral = clamp(-y - 0.23) * (1 - flank)
    # Branching growth bands, a warm inner wrist and lighter load-bearing ridges.
    bands = np.sin(z * 16 + np.sin(y * 15) * 2 + abs(x) * 4.5)
    tendon = 0.18 * np.sin(43 * x + np.sin(z * 18) * 2 + y * 21)
    falloff = 0.815 + 0.145 * bands + tendon * flank
    color = s.skin * falloff[:, None] + s.lip * ventral[:, None] * 0.397
    color += s.armor * (flank * smooth(0.41 - y) * (0.15 + 0.08 * bands))[:, None]
    return color


def weights(s, v, clay, trunk, chains):
    p, n = v[:, :3], v[:, 3:6]
    # Trunk distance prevents the shoulder influence from leaking across the sternum.
    body = map_coordinates(trunk, ((p - clay.lo) / clay.pitch).T, order=1)
    ramp = smooth((body + 0.014) / (0.231 if s.large else 0.158))
    values = np.zeros((len(p), 1 + 4 * len(chains)))
    scores = []
    corrections = []
    for i, (chain, mass) in enumerate(chains):
        a, b, c, d = chain
        r = radius(s, mass)

        def project(x, y):
            return (p - x) @ (y - x) / np.dot(y - x, y - x)

        upper = project(a, b)
        lower = project(b, c)
        on_upper = a + clamp(upper)[:, None] * (b - a)
        on_lower = b + clamp(lower)[:, None] * (c - b)
        du = np.linalg.norm(p - on_upper, axis=1)
        dl = np.linalg.norm(p - on_lower, axis=1)
        # Stop adjacent legs stealing a toe across narrow spaces.
        sole = c.copy()
        sole[2] += 0.30
        pad = c + clamp(project(c, sole))[:, None] * (sole - c)
        distance = np.minimum(np.minimum(du, dl), np.linalg.norm(p - pad, axis=1))
        scores.append(distance)
        # Blend through a plane bisecting the joint rather than by world height.
        k = (p - b) @ unit(unit(b - a) + unit(c - b))
        elbow = smooth(0.5 + k / (r * 1.24 + 0.136))
        wrist = elbow * smooth(
            0.5 + ((p - c) @ unit(unit(c - b) + [0, 0, 0.46]) + 0.043) / (0.175 + 0.61 * r)
        )
        toes = wrist * smooth((p[:, 2] - d[2] + 0.052) / 0.172)
        values[:, 1 + 4 * i : 5 + 4 * i] = np.column_stack(
            (1 - elbow, elbow - wrist, wrist - toes, toes)
        )
        outside = (p - b) @ unit(unit(b - a) - unit(c - b))
        flex = r * (
            0.158 * np.sin(clamp(upper) * np.pi) ** 2 * (1 - elbow)
            + 0.091 * np.sin(clamp(lower) * np.pi) ** 2 * elbow * (1 - wrist)
        )
        # Three independent corrective displacements, signed in the normal direction.
        crease = (r * 0.25) * np.exp(-((k / (r * 0.97)) ** 2)) * np.tanh(outside / (r * 0.61))
        pressure = wrist * (0.026 * (1 - np.abs(n[:, 1])) - 0.013 * np.maximum(0, n[:, 1]))
        corrections.append(np.column_stack((flex, crease, pressure)))
    scores = np.array(scores).T
    pick = np.argmin(scores, axis=1)
    # Smooth shoulder partitions in the narrow webs between adjacent limbs.
    mask = np.exp(-np.minimum(60, (scores - scores.min(1)[:, None]) * 57))
    mask *= ramp[:, None] / mask.sum(1)[:, None]
    values[:, 1:] *= np.repeat(mask, 4, axis=1)
    values[:, 0] = 1 - ramp
    ids = np.argsort(-values, axis=1)[:, :4]
    wt = np.take_along_axis(values, ids, axis=1)
    wt = np.rint(wt / wt.sum(1)[:, None] * 255).astype(np.int32)
    wt[:, 0] += 255 - wt.sum(1)
    ids[wt == 0] = 0
    delta = np.sum(np.stack(corrections, axis=1) * mask[:, :, None], axis=1)
    return ids, wt, np.column_stack((pick + 1, delta))


def encode(v, ids, wt, delta):
    packed = np.zeros(len(v), dtype=DT)
    packed["p"] = v[:, :3]
    packed["n"][:, :3] = np.round(unit(v[:, 3:6]) * 32767)
    packed["c"] = np.round(clamp(v[:, 6:10]) * 255)
    packed["u"] = v[:, 10:14]
    packed["joint"] = ids
    packed["weight"] = wt
    packed["delta"] = delta
    return packed


def plates(idx):
    """Extract hard tissue once from the two resolutions of the existing sculpts."""
    data = (DEST / f"brood{idx}.bytes").read_bytes()
    magic, index, count = struct.unpack_from("<4sII", data)
    assert magic == b"WFB2" and index == idx
    out = {}
    offset = 12
    for i in range(count):
        key, n, t = struct.unpack_from("<III", data, offset)
        offset += 12
        v = np.frombuffer(data, FORMAT, count=n, offset=offset)
        offset += n * 32
        f = np.frombuffer(data, "<u2", count=t, offset=offset).reshape(-1, 3)
        offset += (t * 2 + 3) & ~3
        if key % 16 in (0, 1, 2, 3, 13):
            f = f[v["u"][f[:, 0], 2] != 0]
            used, remap = np.unique(f, return_inverse=True)
            out[key] = (v[used], remap.reshape(f.shape))
    return out


def attach(plate, joint, origin, q, mass):
    # Place rigid armour in rest space, so only the skeleton palette changes at runtime.
    old, f = plate
    v = np.zeros(len(old), dtype=DT)
    scale = np.array([mass, 1, mass])
    for k in ("c", "u"):
        v[k] = old[k]
    v["p"] = origin + q.apply(old["p"] * scale)
    v["n"][:, :3] = np.round(unit(q.apply(old["n"][:, :3] / scale)) * 32767)
    v["joint"][:, 0] = joint
    v["weight"][:, 0] = 255
    return v, f


def model(spec):
    idx, air = spec
    s = Species(idx)
    if air:
        s.skin *= (
            [0.52, 0.78, 0.87] if s.grove else [0.65, 0.61, 0.48] if s.dune else [0.65, 0.88, 0.99]
        )
    chains = list(rest_chains(s, air))
    axes_list = [(np.zeros(3), Rotation.identity())] + [a for c, _ in chains for a in axes(c)]
    clay, trunk = anatomy_volume(s, air, chains)
    out = Part()
    clay.cast(
        out,
        (19800 if s.large else 12200) + len(chains) * 1050,
        lambda x, y, z: painted(s, np.column_stack((x, y, z))),
    )
    v, f = out.build()
    shadow_bake([(v, f, 0)])
    armor = plates(idx)
    payload = struct.pack("<4sIII", b"WFS1", idx, int(air), len(axes_list))
    for point, q in axes_list:
        payload += struct.pack("<7f", *point, *q.as_quat())
    for level in (0, 16):
        if level:
            p, f = simplify(v[:, :3].copy(), f, target_count=int(len(f) * 0.289), agg=5)
            n = vertex_normals(p, f)
            v = np.column_stack([p, n, painted(s, p), np.zeros((len(p), 5))])
        tissue = encode(v, *weights(s, v, clay, trunk, chains))
        core = len(tissue)
        assert np.isfinite(tissue["delta"]).all()
        items = [(tissue, f), attach(armor[level + (13 if air else 0)], 0, *axes_list[0], 1)]
        for i, (_, mass) in enumerate(chains):
            for part in (1, 2, 3):
                j = i * 4 + part
                rigid, faces = attach(armor[level + part], j, *axes_list[j], mass)
                if part == 3:
                    # Claws and toe plates move about the metacarpal joint.
                    rigid["joint"][:, 0] = j + 1
                items.append((rigid, faces))
        total = 0
        tris = []
        for verts, faces in items:
            tris.append(faces + total)
            total += len(verts)
        verts = np.concatenate([a for a, b in items])
        indices = np.concatenate(tris).astype("<u4")
        payload += struct.pack("<4I", total, indices.size, core, f.size)
        payload += verts.tobytes() + indices.tobytes()
    name = f"fascia{idx}" + ("d" if air else "")
    packed = gzip.compress(payload, compresslevel=4, mtime=0)
    (DEST / (name + ".bytes")).write_bytes(struct.pack("<I", len(payload)) + packed)
    print(name, len(v), len(packed), flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("forms", nargs="*", help="e.g. 8 8d for the ice giant and its dragon")
    parser.add_argument("--jobs", type=int, default=2)
    args = parser.parse_args()
    forms = (
        [(int(f[0]), len(f) > 1) for f in args.forms]
        if args.forms
        else [(i, d) for i in range(9) for d in (False, True) if not d or i % 3 == 2]
    )
    with ProcessPoolExecutor(max_workers=args.jobs) as workers:
        list(workers.map(model, forms))
