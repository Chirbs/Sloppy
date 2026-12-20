"""Prepare the original AI-generated wheat ear as a transparent cutout.

Run from the repository root: python3 Tools/generate_wheat_head.py
Requires Pillow (Tools/requirements-textures.txt). The source is an AI-generated
image, not a photograph or a licensed botanical scan.
"""
from pathlib import Path
from PIL import Image

source = Path('Tools/SourceArt/wheat_head_source.png')
out = Path('Assets/Resources/Textures/wheat_head_albedo.png')
image = Image.open(source).convert('RGB')
rgba = Image.new('RGBA', image.size)
source_pixels = image.load()
pixels = rgba.load()
for y in range(image.height):
    for x in range(image.width):
        r, g, b = source_pixels[x, y]
        brightness = max(r, g, b)
        # Black-background key with soft edges; undo black premultiplication.
        alpha = max(0, min(255, (brightness - 5) * 255 // 48))
        if alpha:
            pixels[x, y] = (min(255, r * 255 // alpha), min(255, g * 255 // alpha),
                            min(255, b * 255 // alpha), alpha)
alpha = rgba.getchannel('A')
bounds = alpha.point(lambda a: 255 if a >= 48 else 0).getbbox()
if not bounds:
    raise RuntimeError('No wheat detected against the black background')
left, top, right, bottom = bounds
margin = 12
rgba = rgba.crop((max(0, left - margin), max(0, top - margin),
                  min(image.width, right + margin), min(image.height, bottom + margin)))
rgba.thumbnail((480, 1000), Image.Resampling.LANCZOS)
canvas = Image.new('RGBA', (512, 1024), (0, 0, 0, 0))
canvas.alpha_composite(rgba, ((512 - rgba.width) // 2, (1024 - rgba.height) // 2))
out.parent.mkdir(parents=True, exist_ok=True)
canvas.save(out, optimize=True)
print(out)
