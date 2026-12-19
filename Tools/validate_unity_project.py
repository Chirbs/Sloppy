import json
from pathlib import Path

root = Path(__file__).resolve().parents[1]
manifest = json.loads((root / "Packages/manifest.json").read_text(encoding="utf-8"))
required_packages = {
    "com.unity.render-pipelines.universal",
    "com.unity.ugui",
}
missing = required_packages.difference(manifest.get("dependencies", {}))
if missing:
    raise SystemExit(f"Missing Unity packages: {sorted(missing)}")

version = (root / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8")
if "6000.0.58f2" not in version:
    raise SystemExit("Project editor version is not the documented Unity 6 LTS version")

required_files = [
    "Assets/Scripts/OrchardBootstrap.cs",
    "Assets/Scripts/OrchardWorldBuilder.cs",
    "Assets/Scripts/FarmGame.cs",
    "Assets/Scripts/FirstPersonController.cs",
    "Assets/Scripts/FruitCrop.cs",
    "Assets/Scripts/WheatPatch.cs",
    "Assets/Editor/UnityProjectSetup.cs",
    "Assets/Editor/BuildWindows.cs",
    "BuildWindows.bat",
    "Tools/validate_csharp.py",
]
for relative in required_files:
    path = root / relative
    if not path.is_file() or path.stat().st_size == 0:
        raise SystemExit(f"Missing or empty Unity project file: {relative}")

# Catch truncated source files without pretending to replace a Unity compiler.
for path in (root / "Assets").rglob("*.cs"):
    text = path.read_text(encoding="utf-8")
    if "namespace OrchardShift" not in text and path.parent.name != "Editor":
        raise SystemExit(f"Missing OrchardShift namespace: {path.relative_to(root)}")
    if text.count("{") != text.count("}"):
        raise SystemExit(f"Unbalanced braces: {path.relative_to(root)}")

print("UNITY_PROJECT_STRUCTURE_OK: Unity 6 LTS + URP source and Windows build entrypoint present")
