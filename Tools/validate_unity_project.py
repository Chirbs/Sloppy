import json
import re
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
    "Assets/Resources/Models/grain_cart.obj",
    "Assets/Resources/Textures/grain_cart_albedo.png",
    "Tools/SourceArt/tractor_with_grain_cart.glb",
    "Tools/convert_grain_cart.py",
    "Assets/Resources/Models/barrel_03.obj",
    "Assets/Resources/Textures/barrel_03_albedo.jpg",
    "Assets/Resources/Textures/barrel_03_normal.jpg",
    "Assets/Resources/Textures/barrel_03_mask.png",
    "Assets/Resources/Textures/barn_red_siding_albedo.jpg",
    "Assets/Resources/Textures/barn_red_siding_normal.jpg",
    "Assets/Resources/Models/tool_cart.obj",
    "Assets/Resources/Textures/tool_cart_albedo.jpg",
    "Assets/Resources/Textures/tool_cart_normal.jpg",
    "Assets/Resources/Textures/tool_cart_mask.png",
    "Assets/Resources/Models/tree_stump_01.obj",
    "Assets/Resources/Textures/tree_stump_01_albedo.jpg",
    "Assets/Resources/Textures/tree_stump_01_normal.jpg",
    "Assets/Resources/Textures/tree_stump_01_mask.png",
    "Assets/Resources/TreePack/yard_tree_2.prefab",
    "Assets/Resources/TreePack/tree_2.fbx",
    "Assets/Resources/TreePack/yard_tree_1.prefab",
    "Assets/Resources/TreePack/tree_1.fbx",
    "Assets/Resources/TreePack/trunk-01-1_baseColor.jpeg",
    "Assets/Resources/TreePack/branch-01-1_baseColor.png",
    "Assets/Resources/TreePack/branch-02-1_baseColor.png",
    "Assets/Resources/TreePack/branch-03-1_baseColor.png",
    "Assets/Resources/TreePack/branch-04-1_baseColor.png",
    "Assets/Resources/TreePack/branch-05-1_baseColor.png",
    "Assets/Resources/Models/rock_07.obj",
    "Assets/Resources/Models/rock_09.obj",
    "Assets/Resources/Textures/rock_07_albedo.jpg",
    "Assets/Resources/Textures/rock_07_normal.jpg",
    "Assets/Resources/Textures/rock_09_albedo.jpg",
    "Assets/Resources/Textures/rock_09_normal.jpg",
    "Assets/Resources/Textures/wooden_rough_planks_albedo.jpg",
    "Assets/Resources/Textures/wooden_rough_planks_normal.jpg",
    "Assets/Resources/Textures/worn_corrugated_iron_albedo.jpg",
    "Assets/Resources/Textures/worn_corrugated_iron_normal.jpg",
    "Assets/Resources/Textures/leafy_grass_albedo.jpg",
    "Assets/Resources/Textures/leafy_grass_normal.jpg",
    "Assets/Resources/Textures/wheat_head_albedo.png",
    "Tools/SourceArt/wheat_head_source.png",
    "Tools/generate_wheat_head.py",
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

# Photo maps used by the world need matching import settings and readable source files.
for name in ("wooden_rough_planks", "worn_corrugated_iron", "leafy_grass", "barn_red_siding"):
    for kind, texture_type, srgb in (("albedo", 0, 1), ("normal", 1, 0)):
        path = root / "Assets/Resources/Textures" / f"{name}_{kind}.jpg"
        meta = Path(str(path) + ".meta")
        if not meta.is_file():
            raise SystemExit(f"Missing texture metadata: {meta.relative_to(root)}")
        text = meta.read_text(encoding="utf-8")
        if f"  textureType: {texture_type}\n" not in text or f"    sRGBTexture: {srgb}\n" not in text:
            raise SystemExit(f"Incorrect texture import settings: {meta.relative_to(root)}")
        data = path.read_bytes()
        if not (data.startswith(b"\xff\xd8") and data.endswith(b"\xff\xd9")):
            raise SystemExit(f"Invalid JPEG: {path.relative_to(root)}")

# Verify the scanned prop geometry and the linear RGBA channel-packed maps exist.
for name in ("tool_cart", "tree_stump_01", "barrel_03"):
    obj = (root / "Assets/Resources/Models" / f"{name}.obj").read_text(encoding="utf-8")
    for prefix in ("v ", "vt ", "vn ", "f "):
        if not any(line.startswith(prefix) for line in obj.splitlines()):
            raise SystemExit(f"Missing {prefix!r} in {name}.obj")
    for kind, typ, srgb, extension in (("albedo", 0, 1, "jpg"), ("normal", 1, 0, "jpg"), ("mask", 0, 0, "png")):
        texture = root / "Assets/Resources/Textures" / f"{name}_{kind}.{extension}"
        meta = Path(str(texture) + ".meta")
        text = meta.read_text(encoding="utf-8") if meta.is_file() else ""
        if f"  textureType: {typ}\n" not in text or f"    sRGBTexture: {srgb}\n" not in text:
            raise SystemExit(f"Incorrect texture metadata: {meta.relative_to(root)}")
        data = texture.read_bytes()
        if extension == "png" and not (data.startswith(b"\x89PNG\r\n\x1a\n") and data[25] == 6):
            raise SystemExit(f"Expected an RGBA PNG mask: {texture.relative_to(root)}")
        if extension == "jpg" and not (data.startswith(b"\xff\xd8") and data.endswith(b"\xff\xd9")):
            raise SystemExit(f"Invalid JPEG: {texture.relative_to(root)}")

# Wheat head uses RGBA, mipmapped Texture2D alpha clipping in URP.
head = root / "Assets/Resources/Textures/wheat_head_albedo.png"
head_meta = Path(str(head) + ".meta")
data = head.read_bytes()
if len(data) < 26 or not data.startswith(b"\x89PNG\r\n\x1a\n") or data[25] != 6:
    raise SystemExit("Wheat head must be an RGBA PNG")
meta_text = head_meta.read_text(encoding="utf-8") if head_meta.is_file() else ""
for field in ("  textureType: 0\n", "  textureShape: 1\n", "    sRGBTexture: 1\n", "    enableMipMap: 1\n", "  alphaIsTransparency: 1\n"):
    if field not in meta_text:
        raise SystemExit(f"Wheat head metadata missing {field.strip()}")

# Check the self-contained tree prefab's GUID references and alpha assets.
tree_dir = root / "Assets/Resources/TreePack"
tree_guids = set()
for path in tree_dir.glob("*.meta"):
    match = re.search(r"^guid: ([0-9a-f]{32})$", path.read_text(encoding="utf-8"), re.MULTILINE)
    if not match or match.group(1) in tree_guids:
        raise SystemExit(f"Missing or duplicate tree GUID: {path.relative_to(root)}")
    tree_guids.add(match.group(1))
for path in list(tree_dir.glob("*.mat")) + list(tree_dir.glob("*.prefab")) + list(tree_dir.glob("*.fbx.meta")):
    text = path.read_text(encoding="utf-8")
    refs = set(re.findall(r"guid: ([0-9a-f]{32})", text))
    missing = {guid for guid in refs if not guid.startswith("0000000000000000") and guid not in tree_guids}
    if missing:
        raise SystemExit(f"Unresolved tree GUIDs in {path.relative_to(root)}: {sorted(missing)}")
for model in ("tree_1", "tree_2"):
    if not (tree_dir / f"{model}.fbx").read_bytes().startswith(b"Kaydara FBX Binary"):
        raise SystemExit(f"{model} FBX is missing or is an LFS pointer")
for index in range(1, 6):
    png = tree_dir / f"branch-{index:02}-1_baseColor.png"
    data = png.read_bytes()
    if len(data) < 26 or not data.startswith(b"\x89PNG\r\n\x1a\n") or data[25] != 6:
        raise SystemExit(f"Tree branch requires RGBA PNG: {png.relative_to(root)}")

# Catch truncated source files without pretending to replace a Unity compiler.
for path in (root / "Assets").rglob("*.cs"):
    text = path.read_text(encoding="utf-8")
    if "namespace OrchardShift" not in text and path.parent.name != "Editor":
        raise SystemExit(f"Missing OrchardShift namespace: {path.relative_to(root)}")
    if text.count("{") != text.count("}"):
        raise SystemExit(f"Unbalanced braces: {path.relative_to(root)}")

print("UNITY_PROJECT_STRUCTURE_OK: Unity 6 LTS + URP wheat-harvest slice, PBR texture set, and Windows build entrypoint present")
