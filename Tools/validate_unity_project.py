import json
import re
from pathlib import Path

root = Path(__file__).resolve().parents[1]
manifest = json.loads((root / "Packages/manifest.json").read_text(encoding="utf-8"))
required_packages = {
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.particlesystem": "1.0.0",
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
    "Assets/Scenes/GoldenAcres.unity",
    "Assets/Editor/GaBuild.cs",
    "Assets/Scripts/GoldenAcres/GaGame.cs",
    "Assets/Scripts/GoldenAcres/GaPlayer.cs",
    "Assets/Scripts/GoldenAcres/GaHud.cs",
    "Assets/Scripts/GoldenAcres/GaData.cs",
    "Assets/Scripts/GoldenAcres/GaWorld.cs",
    "Assets/Scripts/GoldenAcres/GaStructures.cs",
    "Assets/Scripts/GoldenAcres/GaProps.cs",
    "Assets/Scripts/GoldenAcres/GaVegetation.cs",
    "Assets/Scripts/GoldenAcres/GaMesh.cs",
    "Assets/Scripts/GoldenAcres/GaMaterials.cs",
    "Assets/Scripts/GoldenAcres/GaCurve.cs",
    "Assets/Scripts/GoldenAcres/GaMapArt.cs",
    "Assets/Scripts/GoldenAcres/GaIcons.cs",
    "Assets/Scripts/GoldenAcres/GaSound.cs",
    "Assets/Shaders/GaBreeze.shader",
    "Assets/Shaders/GaSky.shader",
    "Assets/Resources/Textures/ga_valley.jpg",
    "Assets/Resources/Textures/ga_wheat.png",
    "Assets/Resources/Textures/ga_canopy.png",
    "Assets/Resources/Textures/ga_preview.jpg",
    "Assets/Resources/Fonts/DM_Sans.ttf",
    "Assets/Resources/Fonts/Fraunces.ttf",
    "Assets/Settings/GoldenAcresUniversalPipeline.asset",
    "Assets/Settings/GoldenAcresUniversalRenderer.asset",
    "BuildWindows.bat",
    "Tools/validate_csharp.py",
    "Tools/validate_unity_project.py",
]
for relative in required_files:
    path = root / relative
    if not path.is_file() or path.stat().st_size == 0:
        raise SystemExit(f"Missing or empty Unity project file: {relative}")

# The demo scene must be the (only) build scene and carry the GaGame component.
scene_text = (root / "Assets/Scenes/GoldenAcres.unity").read_text(encoding="utf-8")
scene_meta = (root / "Assets/Scenes/GoldenAcres.unity.meta").read_text(encoding="utf-8")
scene_guid_match = re.search(r"^guid: ([0-9a-f]{32})$", scene_meta, re.MULTILINE)
build_settings = (root / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")
if not scene_guid_match or scene_guid_match.group(1) not in build_settings:
    raise SystemExit("EditorBuildSettings does not reference the GoldenAcres scene GUID")
if "Assets/Scenes/GoldenAcres.unity" not in build_settings or "OrchardShift" in build_settings:
    raise SystemExit("EditorBuildSettings must list only Assets/Scenes/GoldenAcres.unity")

game_meta = (root / "Assets/Scripts/GoldenAcres/GaGame.cs.meta").read_text(encoding="utf-8")
game_guid_match = re.search(r"^guid: ([0-9a-f]{32})$", game_meta, re.MULTILINE)
if not game_guid_match or game_guid_match.group(1) not in scene_text:
    raise SystemExit("GoldenAcres scene does not reference the GaGame script GUID")

# Runtime-loaded textures must import as 2D textures with mipmaps.
for folder in ("Textures",):
    for path in (root / "Assets/Resources" / folder).glob("*.meta"):
        text = path.read_text(encoding="utf-8")
        if "  textureShape: 1\n" not in text:
            raise SystemExit(f"Expected Texture2D textureShape: 1 in {path.relative_to(root)}")
        if "    enableMipMap: 1\n" not in text:
            raise SystemExit(f"Expected mipmaps enabled in {path.relative_to(root)}")

# The Ga shaders are found via Shader.Find at runtime, so they must stay in the
# always-included shader list of GraphicsSettings.
graphics = (root / "ProjectSettings/GraphicsSettings.asset").read_text(encoding="utf-8")
for shader in ("GaBreeze.shader.meta", "GaSky.shader.meta"):
    meta = (root / "Assets/Shaders" / shader).read_text(encoding="utf-8")
    guid = re.search(r"^guid: ([0-9a-f]{32})$", meta, re.MULTILINE).group(1)
    if guid not in graphics:
        raise SystemExit(f"{shader} GUID missing from GraphicsSettings always-included shaders")

# The old OrchardShift project must stay deleted: no runtime script outside
# GoldenAcres, and no references to its scene.
for path in (root / "Assets/Scripts").glob("*.cs"):
    raise SystemExit(f"Unexpected legacy script outside GoldenAcres: {path.relative_to(root)}")
for path in (root / "Assets").rglob("OrchardShift*"):
    raise SystemExit(f"Legacy OrchardShift artifact still present: {path.relative_to(root)}")

# Catch truncated source files without pretending to replace a Unity compiler.
for path in (root / "Assets").rglob("*.cs"):
    text = path.read_text(encoding="utf-8")
    if path.parent.name == "Editor":
        if "GaBuild" not in text:
            raise SystemExit(f"Unexpected editor script: {path.relative_to(root)}")
    elif "namespace OrchardShift" not in text:
        raise SystemExit(f"Missing OrchardShift namespace: {path.relative_to(root)}")
    if text.count("{") != text.count("}"):
        raise SystemExit(f"Unbalanced braces: {path.relative_to(root)}")

print("UNITY_PROJECT_STRUCTURE_OK: Unity 6 LTS + URP Golden Acres farm (GaGame/GaHud/GaPlayer), custom Ga shaders, and Windows build entrypoint present")
