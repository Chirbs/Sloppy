"""Convert the retained CC0 Poly Haven shrub/weed glTF sources to Unity OBJs.

Requires trimesh. Run from the project root:
    python3 Tools/convert_polyhaven_plants.py
The OBJ files contain only geometry (v/vt/vn/f); the matching diffuse and
OpenGL normal textures are prepared separately under Assets/Resources/Textures
(shrub_02_* and weed_plant_02_*), following the same convention as the scanned
rocks already in the project.
"""
from pathlib import Path

import numpy as np
import trimesh

JOBS = [
    ("Tools/SourceArt/shrub_02/2k/shrub_02_2k.gltf", "Assets/Resources/Models/shrub_02.obj", "Shrub02"),
    ("Tools/SourceArt/weed_plant_02/1k/weed_plant_02_1k.gltf", "Assets/Resources/Models/weed_plant_02.obj", "WeedPlant02"),
]


def combined_geometry(source: Path) -> trimesh.Trimesh:
    scene = trimesh.load(source, force="scene", process=False)
    if isinstance(scene, trimesh.Trimesh):
        return scene
    # trimesh >= 4.5 renamed Scene.dump(concatenate=True) to Scene.to_geometry().
    geometry = scene.to_geometry() if hasattr(scene, "to_geometry") else scene.dump(concatenate=True)
    if not isinstance(geometry, trimesh.Trimesh):
        raise TypeError(f"Unexpected combined geometry for {source}: {type(geometry)}")
    return geometry


def write_obj(mesh: trimesh.Trimesh, out: Path, object_name: str) -> None:
    vertices = np.asarray(mesh.vertices, dtype=np.float64)
    normals = np.asarray(mesh.vertex_normals, dtype=np.float64)
    uv = np.asarray(mesh.visual.uv, dtype=np.float64) if hasattr(mesh.visual, "uv") else np.zeros((len(vertices), 2))
    if uv.shape != (len(vertices), 2):
        uv = np.zeros((len(vertices), 2), dtype=np.float64)
    lengths = np.linalg.norm(normals, axis=1, keepdims=True)
    normals = np.divide(normals, np.maximum(lengths, 1e-12))
    lines = [
        "# Poly Haven CC0 (Rico Cilliers; weed: Rico Cilliers, Rob Tuytel), converted by Tools/convert_polyhaven_plants.py",
        f"o {object_name}",
    ]
    lines.extend(f"v {x:.7f} {y:.7f} {z:.7f}" for x, y, z in vertices)
    lines.extend(f"vt {u:.8f} {v:.8f}" for u, v in uv)
    lines.extend(f"vn {x:.7f} {y:.7f} {z:.7f}" for x, y, z in normals)
    faces = np.asarray(mesh.faces, dtype=np.int64) + 1
    lines.extend(f"f {a}/{a}/{a} {b}/{b}/{b} {c}/{c}/{c}" for a, b, c in faces)
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"{out}: {len(faces)} faces, bounds {np.round(mesh.bounds, 3).tolist()}")


if __name__ == "__main__":
    for source, target, name in JOBS:
        write_obj(combined_geometry(Path(source)), Path(target), name)
