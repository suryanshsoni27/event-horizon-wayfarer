"""Inspect the cooked buffers Unity actually loads. No scene or .blend is needed."""

from pathlib import Path
import gzip, json, struct, sys
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from fascia import DEST, DT
from verify import read, budget


def validate(key):
    src = DEST / f"fascia{key}.bytes"
    b = src.read_bytes()
    (size,) = struct.unpack_from("<I", b)
    data = gzip.decompress(b[4:])
    assert len(data) == size and 0 < size < 16 * 1024 * 1024
    signature, idx, air, bones = struct.unpack_from("<4sIII", data)
    assert signature in (b"WFS1", b"WFS2") and idx == int(key[0]) and air == int(key.endswith("d"))
    movers = 5 if signature == b"WFS2" else 0
    end = bones - movers
    assert 17 <= end <= 33 and (end - 1) % 8 == 0
    axes = np.frombuffer(data, "<f4", count=bones * 7, offset=16).reshape(-1, 7)
    assert np.all(np.isfinite(axes)) and np.allclose(np.linalg.norm(axes[:, 3:], axis=1), 1)
    off = 16 + bones * 28
    if movers:
        ticks, contact = struct.unpack_from("<II", data, off)
        assert 0 < contact < ticks - 1 and ticks <= 121
        off += 8
        clip = np.frombuffer(data, "<f4", ticks * movers * 7, off).reshape(ticks, movers, 7)
        off += clip.nbytes
        assert np.isfinite(clip).all()
        assert np.allclose(np.linalg.norm(clip[:, :, 3:], axis=-1), 1, atol=0.001)
        assert np.max(np.abs(clip[[0, -1], :, :6])) < 0.001
        assert np.all(np.ptp(clip[:, :, 3:6], axis=0).max(axis=1) > 0.01)
        assert np.all(np.linalg.norm(clip[:, :, :3], axis=-1) < 0.4)
    parts = read(idx)
    old = budget(idx, parts)["dragon" if air else "ground"]
    report = {"joints": bones, "bytes": len(b)}
    if movers:
        report.update(samples=ticks, contact=contact, limbs=(end - 1) // 4)
    # Hero faces supersede the corresponding legacy head and jaw buffers.
    if idx % 3 == 2:
        src = (DEST / f"visage{idx}.bytes").read_bytes()
        at = 12
        for _ in range(8):
            key_id, n, tri = struct.unpack_from("<3I", src, at)
            at += 12 + n * 48 + ((tri * 2 + 3) & ~3)
            if key_id % 16 in ((14, 15) if air else (8, 4)):
                old["far" if key_id >= 16 else "near"] += tri // 3 - parts[key_id]
        assert at == len(src)
    for label, base in (("near", 0), ("far", 16)):
        count, n, core, core_indices = struct.unpack_from("<4I", data, off)
        off += 16
        v = np.frombuffer(data, DT, count=count, offset=off)
        off += count * DT.itemsize
        f = np.frombuffer(data, "<u4", count=n, offset=off).reshape(-1, 3)
        off += n * 4
        assert f.max() < count and np.isfinite(v["p"]).all() and np.isfinite(v["delta"]).all()
        assert np.allclose(np.linalg.norm(v["n"][:, :3] / 32767, axis=1), 1, atol=0.003)
        assert np.all(v["weight"].sum(1) == 255) and v["joint"].max() < bones
        assert np.all(np.ptp(v["u"][f, 2], axis=1) == 0)
        # Every pair joins at one sealed surface, from sternum to all toe pads.
        g = f[: core_indices // 3]
        assert g.max() < core and f[core_indices // 3 :].min() >= core
        a = g.ravel()
        b = g[:, [1, 2, 0]].ravel()
        graph = coo_matrix((np.ones(len(a)), (a, b)), shape=(core, core)).tocsr()
        groups, labels = connected_components(graph, directed=False)
        assert groups == 1, (key, label, "disconnected", np.bincount(labels))
        assert (graph - graph.T).nnz == 0 and graph.data.max() == 1, (key, label, "nonmanifold")
        assert np.all(np.isfinite(v["u"])) and np.all(np.isfinite(v["delta"]))
        channel = v["delta"][:, 0]
        assert np.all(channel == np.rint(channel))
        assert 0 <= channel.min() <= channel.max() <= (end - 1) // 4
        a0, b0, c0 = v["p"][f].transpose(1, 0, 2)
        cross = np.cross(b0 - a0, c0 - a0)
        area = np.linalg.norm(cross, axis=1)
        normals = v["n"][f][:, :, :3].mean(axis=1)
        agree = np.sum(cross * normals, axis=1) > 0.15 * area * np.linalg.norm(normals, axis=1)
        assert np.mean(agree[area > 3.17e-5]) > 0.96, (key, label, "winding")
        assert np.all(np.abs(v["delta"][:core, 1:]) < 0.2)
        smooth = int((v["weight"][:core, 1] > 0).sum())
        assert smooth > core * 0.21
        used = np.unique(v["joint"][:core][v["weight"][:core] > 0])
        assert np.array_equal(used, np.arange(bones)), (
            key,
            label,
            "missing",
            set(range(bones)) - set(used),
        )
        prior = parts[base + (13 if air else 0)] + sum(parts[base + j] for j in (1, 2, 3)) * (
            (end - 1) // 4
        )
        report[label] = dict(
            body_triangles=len(f),
            core_vertices=core,
            blended=smooth,
            assembled_triangles=old[label] - prior + len(f),
            shell_and_skin_vertices=count,
        )
    assert (
        off == size
        and report["far"]["assembled_triangles"] < report["near"]["assembled_triangles"] * 0.54
    )
    return report


if __name__ == "__main__":
    keys = sys.argv[1:] or list("012345678") + ["2d", "5d", "8d"]
    print(json.dumps({k: validate(k) for k in keys}, indent=2))
