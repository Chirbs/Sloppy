"""Generate lightweight tangent-space normal approximations from authored albedo maps.

Run with Pillow installed: python Tools/generate_texture_normals.py
These derived maps are only a bootstrap; replace them with authored/scanned normals for release.
"""
from pathlib import Path
from PIL import Image, ImageFilter, ImageOps

root = Path(__file__).resolve().parents[1] / "Assets/Resources/Textures"
for source in sorted(root.glob("*_albedo.jpg")):
    gray = ImageOps.grayscale(Image.open(source).convert("RGB")).filter(ImageFilter.GaussianBlur(0.7))
    dx = gray.filter(ImageFilter.Kernel((3, 3), [-1, 0, 1, -2, 0, 2, -1, 0, 1], scale=12, offset=128))
    dy = gray.filter(ImageFilter.Kernel((3, 3), [-1, -2, -1, 0, 0, 0, 1, 2, 1], scale=12, offset=128))
    nx = ImageOps.invert(dx)
    ny = ImageOps.invert(dy)
    nz = Image.new("L", gray.size, 255)
    output = source.with_name(source.name.replace("_albedo.jpg", "_normal.png"))
    Image.merge("RGB", (nx, ny, nz)).save(output, optimize=True)
    print(output.relative_to(root.parent.parent.parent))
