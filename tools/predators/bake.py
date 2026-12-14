"""Author the nine species in SurfaceEcology. Run with tools/predators/requirements.txt."""

from pathlib import Path
import argparse, struct
from concurrent.futures import ProcessPoolExecutor
import numpy as np
import skull
import anatomy
import wings
import lineages
from sculpt import packed, shadow_bake

DEST = Path(__file__).resolve().parents[2] / "UnityProject/Assets/Resources/Predators"


class Species:
    # Linear material swatches. The pale ridges are worn bone, not luminous trim.
    def __init__(self, idx):
        self.idx = idx
        climate, self.role = divmod(idx, 3)
        self.large = self.role == 2
        self.grove, self.dune, self.ice = (climate == i for i in range(3))
        self.nose = 1.687 if self.ice else 1.646 if self.dune else 1.662
        palette = [
            [
                [0.093, 0.156, 0.129],
                [0.108, 0.233, 0.17],
                [0.033, 0.054, 0.047],
                [0.582, 0.499, 0.239],
                [0.748, 0.644, 0.383],
                [0.99, 0.079, 0.171],
            ],
            [
                [0.196, 0.091, 0.044],
                [0.295, 0.117, 0.047],
                [0.051, 0.026, 0.023],
                [0.72, 0.337, 0.095],
                [0.934, 0.726, 0.36],
                [1, 0.195, 0.016],
            ],
            [
                [0.104, 0.192, 0.276],
                [0.258, 0.444, 0.589],
                [0.041, 0.077, 0.135],
                [0.675, 0.811, 0.851],
                [0.854, 0.968, 1],
                [0.056, 0.698, 1],
            ],
        ][climate]
        self.skin, self.armor, self.deep, self.lip, self.bone, self.glow = np.array(palette)
        if idx == 0:
            self.glow = np.array([0.47, 0.92, 0.141])
            self.armor *= np.array([1.3, 1.3, 0.51])
        if idx == 1:
            self.glow = np.array([1, 0.45, 0.083])
            self.armor = np.array([0.421, 0.166, 0.084])
        if idx == 4:
            self.glow = np.array([0.252, 0.971, 0.82])
        if idx == 7:
            self.armor = np.array([0.175, 0.248, 0.517])
        self.tooth = self.bone * 0.45 + skull.arr(skull.IVORY) * 0.55


def model(idx):
    s = Species(idx)
    parts = {8: skull.skull(s), 4: skull.jaw(s)}
    parts.update(
        {
            0: anatomy.body(s),
            1: anatomy.leg(s, True),
            2: anatomy.leg(s, False),
            3: anatomy.talons(s),
            7: anatomy.display(s),
        }
    )
    if s.large:
        lineages.chest(parts[0], s, False)
        sky = Species(idx)
        sky.skin *= (
            [0.52, 0.78, 0.87] if s.grove else [0.65, 0.61, 0.48] if s.dune else [0.65, 0.88, 0.99]
        )
        sky.armor = np.array(
            [0.036, 0.245, 0.198]
            if s.grove
            else [0.16, 0.044, 0.023] if s.dune else [0.087, 0.284, 0.371]
        )
        sky.lip = np.array(
            [0.724, 0.353, 0.193]
            if s.grove
            else [0.834, 0.233, 0.052] if s.dune else [0.478, 0.801, 0.89]
        )
        parts[13] = anatomy.body(sky)
        lineages.chest(parts[13], sky, True)
        parts[14] = skull.skull(sky, airborne=True)
        parts[15] = skull.jaw(sky)
        parts[9] = wings.sail(sky)
        parts[10] = wings.neck(sky)
        parts[11] = wings.rudder(s)
    if s.role == 1:
        parts[11] = wings.rudder(s)
        parts[12] = wings.ray_fin(s)
        parts[13] = wings.ray_shell(s)
    if s.dune or idx == 0:
        parts[5] = anatomy.appendage(s, False)
    if s.dune and s.role != 1:
        parts[6] = anatomy.appendage(s, True)
    sculpt = parts
    parts = {k: part.build() for k, part in sculpt.items()}
    if s.large:
        lineages.shape(s, parts)
        shadow_bake([(*parts[14], 0), (*parts[15], skull.HINGE)])
    shadow_bake([(*parts[8], 0), (*parts[4], skull.HINGE)])
    for key, (v, f) in parts.items():
        if key not in (8, 4, 14, 15):
            shadow_bake([(v, f, 0)])
    for key, source in sculpt.items():
        parts[key + 16] = (parts[key][0], np.concatenate(source.distant))
    geom = b"".join(struct.pack("<I", part) + packed(data) for part, data in sorted(parts.items()))
    (DEST / f"brood{idx}.bytes").write_bytes(struct.pack("<4sII", b"WFB2", idx, len(parts)) + geom)
    print(idx, {j: len(v) for j, (v, f) in parts.items()}, flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("rows", type=int, nargs="*", default=list(range(9)))
    parser.add_argument("--jobs", type=int, default=2)
    args = parser.parse_args()
    DEST.mkdir(parents=True, exist_ok=True)
    with ProcessPoolExecutor(max_workers=args.jobs) as pool:
        list(pool.map(model, args.rows))
