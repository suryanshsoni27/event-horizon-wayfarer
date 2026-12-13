"""Bake the three CC0 Saltglass furnishings into shared UVs and metal/smoothness maps."""

import hashlib
import io
import json
import struct
import subprocess
from pathlib import Path
from urllib.request import Request, urlopen

import numpy as np
from PIL import Image

OUT = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources/FirstLight/Furnishings"
TILE = 1024
BORDER = 6
MODELS = [
    ("sofa_02", "Settee", [""]),
    ("mid_century_lounge_chair", "LoungeChair", [""]),
    ("potted_plant_01", "ParlourPlant", ["pot_", "leaves_"]),
]


def fetch(url, digest=None):
    request = Request(url, headers={"User-Agent": "Wayfarer Saltglass asset integration"})
    with urlopen(request, timeout=40) as stream:
        blob = stream.read()
    if digest and hashlib.md5(blob).hexdigest() != digest:
        raise ValueError(f"Content checksum mismatch for {url}")
    return blob


def asset(spec):
    return fetch(spec["url"], spec["md5"])


def tex(files, key, suffix="jpg"):
    source = files[key]["1k"]
    fmt = suffix if suffix in source else next(iter(source))
    return Image.open(io.BytesIO(asset(source[fmt])))


def accessor(doc, data, index):
    acc = doc["accessors"][index]
    view = doc["bufferViews"][acc["bufferView"]]
    dtype = np.dtype({5123: "<u2", 5125: "<u4", 5126: "<f4"}[acc["componentType"]])
    dim = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[acc["type"]]
    return np.ndarray(
        (acc["count"], dim),
        dtype,
        data,
        offset=view.get("byteOffset", 0) + acc.get("byteOffset", 0),
        strides=(view.get("byteStride", dim * dtype.itemsize), dtype.itemsize),
    )


def collect_model(doc, data, first, name):
    lines = ["# Poly Haven CC0. Original mesh, normals and texture coordinates.", "o " + name]
    offset = 1
    for node in doc["nodes"]:
        # These static source props have flat, unrotated object hierarchies.
        assert not any(k in node for k in ("rotation", "matrix", "children"))
        scale = np.asarray(node.get("scale", [1, 1, 1]))
        for piece in doc["meshes"][node["mesh"]]["primitives"]:
            attrs = piece["attributes"]
            positions = accessor(doc, data, attrs["POSITION"]) * scale + node.get(
                "translation", [0, 0, 0]
            )
            normals = accessor(doc, data, attrs["NORMAL"]) / scale
            normals /= np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-8)
            uv = accessor(doc, data, attrs["TEXCOORD_0"])
            indices = accessor(doc, data, piece["indices"]).ravel().astype("<u4")
            budgets = {
                "potted_plant_01_stem": 850,
                "potted_plant_01_pebbles": 700,
                "potted_plant_01_pot": 750,
                "potted_plant_01_leaves": 4200,
            }
            if node["name"] in budgets:
                # Keep the silhouette and the source UVs without rendering every scanned pebble.
                packed = np.column_stack((positions, normals, uv)).astype("<f4")
                payload = struct.pack("<I", len(positions)) + packed.tobytes() + indices.tobytes()
                helper = Path(__file__).with_name("simplify_saltglass_mesh.cjs")
                reduced = subprocess.check_output(
                    ["node", str(helper), str(budgets[node["name"]])], input=payload
                )
                indices = np.frombuffer(reduced, "<u4")
            selected, mapping = np.unique(indices, return_inverse=True)
            positions, normals, uv = positions[selected], normals[selected], uv[selected]
            band = first + piece["material"]
            floor = np.array([band % 2, band // 2]) * TILE + BORDER
            atlas = (floor + uv * (TILE - 2 * BORDER)) / (2 * TILE)
            lines.extend("v %.6f %.6f %.6f" % tuple(row) for row in positions)
            lines.extend("vn %.6f %.6f %.6f" % tuple(row) for row in normals)
            lines.extend(f"vt {u:.7f} {1-v:.7f}" for u, v in atlas)
            indices = mapping.reshape(-1, 3) + offset
            for tri in indices:
                lines.append("f " + " ".join(f"{v}/{v}/{v}" for v in tri))
            offset += len(positions)
    (OUT / (name + ".obj")).write_text("\n".join(lines) + "\n")


def fill(atlas, img, slot):
    img = img.resize((TILE - 2 * BORDER, TILE - 2 * BORDER), Image.Resampling.LANCZOS)
    array = np.asarray(img)
    padding = ((BORDER, BORDER), (BORDER, BORDER), (0, 0))
    atlas.paste(
        Image.fromarray(np.pad(array, padding, "edge")), ((slot % 2) * TILE, (slot // 2) * TILE)
    )


def main():
    OUT.mkdir(exist_ok=True)
    colour = Image.new("RGBA", (2 * TILE, 2 * TILE))
    normal = Image.new("RGB", colour.size)
    surface = Image.new("RGBA", colour.size)
    slot = 0
    for source, name, materials in MODELS:
        files = json.loads(fetch("https://api.polyhaven.com/files/" + source))
        model = files["gltf"]["1k"]["gltf"]
        doc = json.loads(asset(model))
        binary = asset(model["include"][doc["buffers"][0]["uri"]])
        collect_model(doc, binary, slot, name)
        for prefix in materials:
            pigment = tex(files, prefix + "diff" if prefix else "Diffuse").convert("RGBA")
            if prefix == "leaves_":
                pigment.putalpha(tex(files, "leaves_alpha", "png").convert("L"))
            relief = tex(files, prefix + "nor_gl").convert("RGB")
            ao, rough, metal = tex(files, prefix + "arm").convert("RGB").split()
            mask = Image.merge("RGBA", (metal, ao, rough, rough.point(lambda x: 255 - x)))
            fill(colour, pigment, slot)
            fill(normal, relief, slot)
            fill(surface, mask, slot)
            slot += 1
    colour.save(OUT / "SaltglassUpholstery.png", optimize=True)
    normal.save(OUT / "SaltglassTangent.jpg", quality=90, subsampling=0)
    surface.save(OUT / "SaltglassFinishes.png", optimize=True)


if __name__ == "__main__":
    main()
