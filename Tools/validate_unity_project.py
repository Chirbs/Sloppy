import json
from pathlib import Path

root = Path(__file__).resolve().parents[1]
manifest = json.loads((root / "Packages/manifest.json").read_text(encoding="utf-8"))
required_packages = {
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.physics": "1.0.0",
    "com.unity.render-pipelines.universal": "17.7.0",
    "com.unity.ugui": "2.7.0",
}
for package, expected in required_packages.items():
    actual = manifest.get("dependencies", {}).get(package)
    if actual != expected:
        raise SystemExit(f"{package} must be pinned to {expected}; found {actual!r}")

version = (root / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8")
if "6000.7.1f1" not in version:
    raise SystemExit("Project editor version must be Unity 6.7 LTS (6000.7.1f1)")

required_files = [
    "Assets/Scripts/OrchardBootstrap.cs",
    "Assets/Scripts/WheatWorldBuilder.cs",
    "Assets/Scripts/FarmGame.cs",
    "Assets/Scripts/FirstPersonController.cs",
    "Assets/Scripts/FarmVehicle.cs",
    "Assets/Scripts/FarmStation.cs",
    "Assets/Scripts/WheatPatch.cs",
    "Assets/Editor/UnityProjectSetup.cs",
    "Assets/Editor/PhotorealTextureImporter.cs",
    "Assets/Editor/BuildWindows.cs",
    "Assets/Resources/Skyboxes/wheatfield_dawn.jpg",
    "Assets/Resources/Models/rock_07.obj",
    "Assets/Resources/Models/rock_09.obj",
    "Assets/Resources/Textures/rock_07_albedo.jpg",
    "Assets/Resources/Textures/rock_07_normal.jpg",
    "Assets/Resources/Textures/rock_09_albedo.jpg",
    "Assets/Resources/Textures/rock_09_normal.jpg",
    "Assets/Resources/Textures/wheat_albedo.jpg",
    "Assets/Resources/Textures/wheat_normal.png",
    "Assets/Resources/Textures/field_soil_albedo.jpg",
    "Assets/Resources/Textures/field_soil_normal.png",
    "Assets/Resources/Textures/weathered_wood_albedo.jpg",
    "Assets/Resources/Textures/weathered_wood_normal.png",
    "Assets/Resources/Textures/barn_concrete_albedo.jpg",
    "Assets/Resources/Textures/barn_concrete_normal.png",
    "Assets/Resources/Textures/galvanized_steel_albedo.jpg",
    "Assets/Resources/Textures/galvanized_steel_normal.png",
    "Assets/Resources/Textures/harvester_yellow_paint_albedo.jpg",
    "Assets/Resources/Textures/harvester_yellow_paint_normal.png",
    "Assets/Resources/Textures/farm_tire_rubber_albedo.jpg",
    "Assets/Resources/Textures/farm_tire_rubber_normal.png",
    "BuildWindows.bat",
    "Tools/validate_csharp.py",
    "Tools/generate_texture_normals.py",
    "Tools/requirements-textures.txt",
]
for relative in required_files:
    path = root / relative
    if not path.is_file() or path.stat().st_size == 0:
        raise SystemExit(f"Missing or empty Unity project file: {relative}")

# All runtime-loaded photographic textures must import as Texture2D, not cubemaps.
for folder in ("Textures", "Skyboxes"):
    for path in (root / "Assets/Resources" / folder).glob("*.meta"):
        text = path.read_text(encoding="utf-8")
        if "  textureShape: 1\n" not in text:
            raise SystemExit(f"Expected Texture2D textureShape: 1 in {path.relative_to(root)}")

# Catch truncated source files without pretending to replace a Unity compiler.
for path in (root / "Assets").rglob("*.cs"):
    text = path.read_text(encoding="utf-8")
    if "namespace OrchardShift" not in text and path.parent.name != "Editor":
        raise SystemExit(f"Missing OrchardShift namespace: {path.relative_to(root)}")
    if text.count("{") != text.count("}"):
        raise SystemExit(f"Unbalanced braces: {path.relative_to(root)}")

print("UNITY_PROJECT_STRUCTURE_OK: Unity 6 LTS + URP wheat-harvest slice, PBR texture set, and Windows build entrypoint present")
