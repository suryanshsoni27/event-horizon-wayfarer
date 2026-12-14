"""Validate the actual Unity resources without starting an editor. Also reports assembled mesh costs."""

from pathlib import Path
import json, struct
import numpy as np

ROOT = Path(__file__).resolve().parents[2] / "UnityProject/Assets/Resources/Predators"
FORMAT = np.dtype([("p", "<f4", 3), ("n", "<i2", 4), ("c", "u1", 4), ("u", "<f2", 4)])


def read(index):
    data = (ROOT / f"brood{index}.bytes").read_bytes()
    magic, asset, count = struct.unpack_from("<4sII", data)
    assert magic == b"WFB2" and asset == index and 14 <= count <= 30
    at = 12
    parts = {}
    bounds = {}
    for j in range(count):
        bone, n, t = struct.unpack_from("<III", data, at)
        at += 12
        assert 3 <= n < 65536 and 3 <= t <= 1000000 and t % 3 == 0
        assert bone not in parts and bone < 32
        v = np.frombuffer(data, FORMAT, count=n, offset=at)
        at += n * FORMAT.itemsize
        f = np.frombuffer(data, "<u2", count=t, offset=at).reshape(-1, 3)
        at += (2 * t + 3) & ~3
        assert f.max() < n and np.isfinite(v["p"]).all() and np.isfinite(v["u"]).all()
        normals = v["n"][:, :3] / 32767
        assert np.allclose(np.linalg.norm(normals, axis=1), 1, atol=0.002)
        assert np.all(np.ptp(v["u"][f, 2], axis=1) == 0)
        if bone % 16 in (8, 14):
            assert set([5, 6]).issubset(set(v["u"][:, 2]))
        a, b, c = v["p"][f].transpose(1, 0, 2)
        face = np.cross(b - a, c - a)
        reference = normals[f].mean(1)
        nonzero = np.linalg.norm(face, axis=1) > 3.17e-5
        agree = (reference * face).sum(1) > 0
        assert np.mean(agree[nonzero]) > 0.96, (asset, bone)
        parts[bone] = t // 3
        bounds[bone] = np.ptp(v["p"], axis=0)
    assert at == len(data)
    assert set(parts) == {b % 16 + k for b in parts for k in (0, 16)}
    if index % 3 == 2:
        # Distinct torso, cranium and mandible in both mesh tiers.
        for lod in (0, 16):
            for ground, air in ((0, 13), (8, 14), (4, 15)):
                assert np.linalg.norm(bounds[ground + lod] - bounds[air + lod]) > 0.05
    return parts


def budget(index, parts):
    pairs = [2, 3, 3, 4, 3, 3, 2, 2, 2][index]
    pack = [0, 4, 8, 7, 7] + [1, 2, 3] * 2 * pairs
    if 5 in parts:
        pack += [5] * (3 if index == 0 else 4)
    if 6 in parts:
        pack += [6, 6]
    variants = {"ground": pack}
    if index % 3 == 2:
        variants["dragon"] = [13, 15, 14, 9, 9, 10] + [11] * 8 + [1, 2, 3] * 4
    if index % 3 == 1:
        variants["ray"] = [4, 8, 12, 12, 13] + [11] * 7
    summary = {}
    for label, model in variants.items():
        near, far = [sum(parts[bone + k] for bone in model) for k in (0, 16)]
        assert 0 < far < near * 0.5 and near < 200000
        summary[label] = {"near": near, "far": far}
    return summary


if __name__ == "__main__":
    assert (ROOT / "relief.bytes").stat().st_size == 1024**2 * 4
    print(json.dumps({i: budget(i, read(i)) for i in range(9)}, indent=2))
