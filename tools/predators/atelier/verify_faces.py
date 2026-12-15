"""Run outside Unity to verify every runtime vertex, shape delta, LOD and draw budget."""

from struct import unpack_from
import json
import numpy as np
from portrait import RES, TITLES, PARTS, RUNTIME, normalize


def check(idx):
    parts = PARTS if idx in TITLES else (8, 4, 24, 20)
    data = (RES / f"visage{idx}.bytes").read_bytes()
    assert unpack_from("<4sII", data) == (b"WFF1", idx, len(parts))
    at = 12
    report = {}
    for part in parts:
        key, n, count = unpack_from("<III", data, at)
        assert part == key and 3 < n <= 65535 and 0 < count <= 1000000 and count % 3 == 0
        at += 12
        m = np.frombuffer(data, RUNTIME, n, at)
        at += n * RUNTIME.itemsize
        f = np.frombuffer(data, "<u2", count, at).reshape(-1, 3)
        at += (count * 2 + 3) & ~3
        assert f.max() < n
        assert np.unique(f).size == n
        for field in ("p", "snarl", "blink", "uv"):
            assert np.isfinite(m[field]).all()
        normals = m["n"][:, :3] / 32767.0
        assert np.allclose(np.linalg.norm(normals, axis=1), 1, atol=0.002)
        a, b, c = m["p"][f].transpose(1, 0, 2)
        fn = np.cross(b - a, c - a)
        live = np.linalg.norm(fn, axis=1) ** 2 >= 1e-9
        agreement = np.sum(normalize(fn) * normalize(normals[f].sum(1)), axis=1)
        good = np.mean(agreement[live] > 0.15)
        assert good > 0.96, (idx, key, good)
        layer = m["uv"][:, 2]
        assert np.ptp(layer[f], axis=1).max() < 0.01
        assert np.max(np.abs(m["snarl"][:, :3])) < 0.4
        assert np.max(np.abs(m["blink"][:, :3])) < 0.18
        assert np.all((m["snarl"][:, 3] >= 0) & (m["snarl"][:, 3] <= 1))
        assert np.all(m["snarl"][layer == 6] == 0)
        assert np.all(m["blink"][layer == 6] == 0)
        flex = np.linalg.norm(m["snarl"][:, :3].astype(float), axis=1) > 0.005
        assert flex.sum() > 30
        if part % 16 in (8, 14):
            assert {5, 6, 22, 24} <= set(layer)
            lid = m["blink"][layer == 22, :3].astype(float)
            # Both upper and lower eyelids must close, on both sides.
            assert lid[:, 1].min() < -0.024 and lid[:, 1].max() > 0.014
            for side in [-1, 1]:
                assert np.any((layer == 22) & (m["p"][:, 0] * side > 0) & (m["blink"][:, 3] > 0.02))
        assert np.count_nonzero(m["snarl"][:, 3] > 0.5) > 45
        report[key] = {
            "triangles": count // 3,
            "vertices": n,
            "winding": round(float(good), 5),
            "snarl_vertices": int(flex.sum()),
            "moving_lid_vertices": int(np.sum(m["blink"][:, 3] > 0.001)),
        }
    assert at == len(data)
    for key in parts[: len(parts) // 2]:
        assert report[key + 16]["triangles"] < report[key]["triangles"] * 0.46
    return report


if __name__ == "__main__":
    print(json.dumps({i: check(i) for i in range(9)}, indent=2))
