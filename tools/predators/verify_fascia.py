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
    assert signature == b"WFS1" and idx == int(key[0]) and air == int(key.endswith("d"))
    assert 17 <= bones <= 33 and bones % 4 == 1
    axes = np.frombuffer(data, "<f4", count=bones * 7, offset=16).reshape(-1, 7)
    assert np.all(np.isfinite(axes)) and np.allclose(np.linalg.norm(axes[:, 3:], axis=1), 1)
    off = 16 + bones * 28
    parts = read(idx)
    old = budget(idx, parts)["dragon" if air else "ground"]
    report = {"joints": bones, "bytes": len(b)}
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
            (bones - 1) // 4
        )
        report[label] = dict(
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
