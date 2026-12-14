"""Validate the exact shared cut contours of the nine breakable Blender models."""

from struct import unpack_from
import json
import numpy as np
from portrait import RES


def inspect(region):
    data = (RES / f"outcrop{region}.bytes").read_bytes()
    assert unpack_from("<4sIII", data) == (b"WFO1", region, 3, 4)
    at = 16
    shapes = []
    for variant in range(3):
        previous = None
        total = 0
        for cut in range(4):
            n, count = unpack_from("<II", data, at)
            assert 3 < n <= 4096 and count % 3 == 0 and 0 < count <= 65535
            at += 8
            v = np.frombuffer(data, "<f4", n * 5, at).reshape(n, 5)
            at += 20 * n
            f = np.frombuffer(data, "<i4", count, at).reshape(-1, 3)
            at += count * 4
            assert np.isfinite(v).all() and f.min() >= 0 and f.max() < n
            assert np.ptp(v[f, 3], axis=1).max() == 0
            assert set(v[:, 3]) <= {10, 11, 12, 13, 14}
            a, b, c = v[f, :3].transpose(1, 0, 2)
            assert np.min(np.linalg.norm(np.cross(b - a, c - a), axis=1)) > 1e-9
            ring = {tuple(p) for p in v[v[:, 3] == 10, :3]}
            if previous is not None:
                shared = previous & ring
                assert len(shared) == (10, 14, 8)[region], (region, variant, cut, len(shared))
            previous = ring
            total += count // 3
        shapes.append(total)
    assert at == len(data)
    return shapes


if __name__ == "__main__":
    print(json.dumps({r: inspect(r) for r in range(3)}, indent=2))
