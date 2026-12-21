"""Offline checks for the CC0 plant conversions; Unity import still needs Play Mode."""
import hashlib
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

import numpy as np
import trimesh

root = Path(__file__).resolve().parents[1]
jobs = [
    ("Tools/SourceArt/shrub_02", "Assets/Resources/Models/shrub_02.obj", "Tools/SourceArt/shrub_02/2k/shrub_02_2k.gltf", 27254),
    ("Tools/SourceArt/weed_plant_02", "Assets/Resources/Models/weed_plant_02.obj", "Tools/SourceArt/weed_plant_02/1k/weed_plant_02_1k.gltf", 11116),
]


def combined(source: Path) -> trimesh.Trimesh:
    scene = trimesh.load(source, force="scene", process=False)
    if isinstance(scene, trimesh.Trimesh):
        return scene
    return scene.to_geometry() if hasattr(scene, "to_geometry") else scene.dump(concatenate=True)


for _source_dir, obj_rel, gltf_rel, faces in jobs:
    obj = root / obj_rel
    text = obj.read_text(encoding="utf-8")
    assert "mtllib " not in text
    assert text.count("\nvt ") == combined(root / gltf_rel).vertices.shape[0]
    assert text.count("\nvn ") == combined(root / gltf_rel).vertices.shape[0]
    model = trimesh.load(obj, force="scene", process=False)
    model_faces = sum(len(g.faces) for g in model.geometry.values())
    assert model_faces == faces, (obj_rel, model_faces, faces)
    assert np.allclose(combined(root / gltf_rel).bounds, model.bounds, atol=1e-5)

builder = (root / "Assets/Scripts/WheatWorldBuilder.cs").read_text(encoding="utf-8")
for snippet in ("Models/shrub_02", "Models/weed_plant_02", "CreateScannedPlants"):
    assert snippet in builder, snippet

with tempfile.TemporaryDirectory() as directory:
    temp = Path(directory)
    for source_dir, obj_rel, _gltf, _faces in jobs:
        shutil.copytree(root / source_dir, temp / source_dir)
        (temp / obj_rel).parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(root / "Tools/convert_polyhaven_plants.py", temp / "Tools/convert_polyhaven_plants.py")
    subprocess.run([sys.executable, str(temp / "Tools/convert_polyhaven_plants.py")], cwd=temp, check=True, capture_output=True, text=True)
    for _source_dir, obj_rel, _gltf, _faces in jobs:
        reference = root / obj_rel
        regenerated = temp / obj_rel
        assert hashlib.sha256(reference.read_bytes()).digest() == hashlib.sha256(regenerated.read_bytes()).digest(), obj_rel

print("POLYHAVEN_PLANTS_OFFLINE_OK: CC0 shrub/weed OBJ conversions are reproducible")
