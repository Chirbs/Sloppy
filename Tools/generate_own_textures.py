"""Generate original procedural textures for Golden Field (no external art).

Requires numpy and Pillow. Run from the project root:
    python3 Tools/generate_own_textures.py
Outputs seamless-atlas style PBR helpers under Assets/Resources/Textures:
canopy leaf colour/normal, bark colour/normal, alpha grass blades, a puddle
normal map and a soft cloud sprite. Deterministic (fixed seeds); .meta files
are created from existing project templates when missing.
"""
from pathlib import Path
import math
import uuid

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets/Resources/Textures"
TEMPLATES = {
    "albedo": ROOT / "Assets/Resources/Textures/field_soil_albedo.jpg.meta",
    "normal": ROOT / "Assets/Resources/Textures/field_soil_normal.png.meta",
    "alpha": ROOT / "Assets/Resources/Textures/wheat_head_albedo.png.meta",
}


def ensure_meta(path: Path, kind: str) -> None:
    meta = path.with_suffix(path.suffix + ".meta")
    if meta.exists():
        return
    text = TEMPLATES[kind].read_text(encoding="utf-8")
    lines = text.splitlines()
    lines[1] = f"guid: {uuid.uuid5(uuid.NAMESPACE_URL, str(path.relative_to(ROOT))).hex}"
    meta.write_text("\n".join(lines) + "\n", encoding="utf-8")


def save(image: Image.Image, name: str, kind: str) -> None:
    path = OUT / name
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path, optimize=True)
    ensure_meta(path, kind)
    print(f"{path.relative_to(ROOT)} {image.size} {path.stat().st_size} bytes")


def fractal_noise(rng: np.random.Generator, shape: tuple[int, int], octaves: int = 5, max_freq: int = 48) -> np.ndarray:
    """Tileable fractal noise from integer-frequency sinusoids."""
    h, w = shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float64)
    xx /= w
    yy /= h
    out = np.zeros(shape, dtype=np.float64)
    amp = 1.0
    total = 0.0
    for octave in range(octaves):
        freq = max(1, int(round((2 ** octave) * rng.uniform(0.75, 1.25))))
        freq = min(freq, max_freq)
        for _ in range(3):
            fx = int(rng.integers(0, freq + 1))
            fy = int(rng.integers(0, freq + 1))
            if fx == 0 and fy == 0:
                continue
            phase = rng.uniform(0.0, 2.0 * math.pi)
            out += amp * np.sin(2.0 * math.pi * (fx * xx + fy * yy) + phase)
            total += amp
        amp *= 0.55
    out /= max(total, 1e-6)
    return out * 0.5 + 0.5


def height_to_normal(height: np.ndarray, strength: float = 2.2) -> Image.Image:
    h = (height - height.min()) / max(1e-6, float(height.max() - height.min()))
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    normals = np.dstack((-dx, dy, np.ones_like(h)))
    normals /= np.maximum(1e-6, np.linalg.norm(normals, axis=2, keepdims=True))
    rgb = np.uint8(np.clip((normals * 0.5 + 0.5) * 255.0, 0, 255))
    return Image.fromarray(rgb, "RGB")


def canopy_textures() -> None:
    size = 1024
    rng = np.random.default_rng(120319)
    base = fractal_noise(rng, (size, size), 6, 64)
    dark = np.array([34, 58, 26], dtype=np.float64)
    light = np.array([92, 128, 58], dtype=np.float64)
    rgb = dark[None, None, :] * (1.0 - base[..., None]) + light[None, None, :] * base[..., None]
    image = Image.fromarray(np.uint8(np.clip(rgb, 0, 255)), "RGB").convert("RGBA")
    height = Image.new("L", (size, size), 105)
    palette = [(52, 92, 34), (64, 112, 40), (78, 132, 48), (44, 82, 30), (96, 142, 58), (58, 104, 38)]
    for i in range(850):
        cx = float(rng.uniform(0, size))
        cy = float(rng.uniform(0, size))
        length = float(rng.uniform(26, 66))
        width = length * float(rng.uniform(0.34, 0.5))
        angle = float(rng.uniform(0, 360))
        color = palette[int(rng.integers(0, len(palette)))]
        sprite = Image.new("RGBA", (int(length * 2), int(width * 2) + 4), (0, 0, 0, 0))
        draw = ImageDraw.Draw(sprite)
        w2, h2 = sprite.size
        draw.polygon([(4, h2 // 2), (w2 - 5, h2 // 2 - 2), (w2 - 16, h2 // 2), (w2 - 5, h2 // 2 + 2)], fill=color + (255,))
        draw.ellipse([5, 3, w2 - 5, h2 - 4], fill=color + (255,))
        vein = tuple(max(0, int(c * 0.62)) for c in color)
        draw.line([(8, h2 // 2), (w2 - 9, h2 // 2)], fill=vein + (255,), width=2)
        rotated = sprite.rotate(angle, expand=True, resample=Image.BICUBIC)
        mask = Image.new("L", rotated.size, 0)
        md = ImageDraw.Draw(mask)
        md.ellipse([4, 4, rotated.size[0] - 5, rotated.size[1] - 5], fill=205)
        mask = mask.rotate(0).filter(ImageFilter.GaussianBlur(1.2))
        offsets = [(0, 0)]
        if cx < rotated.size[0] or cx > size - rotated.size[0]:
            offsets += [(-size, 0), (size, 0)]
        if cy < rotated.size[1] or cy > size - rotated.size[1]:
            offsets += [(0, -size), (0, size), (-size, -size), (size, -size), (-size, size), (size, -size)]
        for dx, dy in offsets:
            pos = (int(cx - rotated.size[0] / 2 + dx), int(cy - rotated.size[1] / 2 + dy))
            image.alpha_composite(rotated, pos)
            height.paste(Image.new("L", rotated.size, 190), pos, mask)
    rgb_out = image.convert("RGB")
    h = np.asarray(height, dtype=np.float64) / 255.0
    h = 0.55 * h + 0.45 * base
    save(rgb_out, "canopy_leaf_albedo.jpg", "albedo")
    save(height_to_normal(h, 2.6), "canopy_leaf_normal.png", "normal")


def bark_textures() -> None:
    size = 1024
    rng = np.random.default_rng(77031)
    h, w = size, size
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float64)
    height = np.zeros((h, w), dtype=np.float64)
    # Vertical ridges: fast variation across x, slow along y.
    for freq, amp in [(5, 0.5), (11, 0.32), (23, 0.2), (47, 0.12), (91, 0.06)]:
        phase = rng.uniform(0, 2 * math.pi)
        height += amp * np.sin(2 * math.pi * (freq * xx / w) + 0.35 * np.sin(2 * math.pi * 2 * yy / h + phase) + phase)
    height += 0.22 * fractal_noise(rng, (h, w), 4, 32)
    height = (height - height.min()) / max(1e-6, height.max() - height.min())
    dark = np.array([74, 56, 40], dtype=np.float64)
    light = np.array([138, 112, 84], dtype=np.float64)
    rgb = dark[None, None, :] * (1 - height[..., None]) + light[None, None, :] * height[..., None]
    image = Image.fromarray(np.uint8(np.clip(rgb, 0, 255)), "RGB")
    draw = ImageDraw.Draw(image)
    hdraw = ImageDraw.Draw(height_image := Image.fromarray(np.uint8(height * 255), "L"))
    for _ in range(46):  # deep vertical cracks, dark in colour and height alike
        x = float(rng.uniform(0, size))
        y0 = float(rng.uniform(-40, size * 0.5))
        length = float(rng.uniform(180, 620))
        drift = float(rng.uniform(-14, 14))
        pts = [(x + drift * math.sin(t * 3.1), y0 + length * t) for t in np.linspace(0, 1, 14)]
        width = int(rng.integers(2, 6))
        draw.line(pts, fill=(38, 28, 20), width=width)
        hdraw.line(pts, fill=25, width=width)
    for _ in range(7):  # knots
        cx, cy = rng.uniform(40, size - 40, 2)
        rx, ry = rng.uniform(12, 30), rng.uniform(18, 42)
        draw.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], outline=(52, 38, 26), width=4)
        hdraw.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], outline=60, width=4)
    harr = np.asarray(height_image, dtype=np.float64) / 255.0
    save(image, "bark_albedo.jpg", "albedo")
    save(height_to_normal(harr, 3.0), "bark_normal.png", "normal")


def grass_texture() -> None:
    size = 512
    rng = np.random.default_rng(424242)
    image = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    greens = [(58, 104, 36), (72, 124, 42), (88, 140, 52), (46, 88, 30), (120, 150, 66), (150, 138, 72)]
    for i in range(560):
        x0 = float(rng.uniform(4, size - 5))
        height = float(rng.uniform(150, 495))
        bend = float(rng.uniform(-58, 58))
        color = greens[int(rng.integers(0, len(greens)))]
        base_w = float(rng.uniform(2.2, 4.2))
        steps = 9
        prev = None
        for s in range(steps + 1):
            t = s / steps
            x = x0 + bend * t * t
            y = size - height * t
            if prev is not None:
                width = max(1, int(round(base_w * (1.0 - 0.75 * t))))
                draw.line([prev, (x, y)], fill=color + (255,), width=width)
            prev = (x, y)
        tip_x, tip_y = prev
        if i % 9 == 4:  # seed head
            for k in range(5):
                yy = tip_y - k * 5
                draw.ellipse([tip_x - 4, yy - 7, tip_x + 1, yy + 3], fill=(196, 172, 96, 255))
                draw.ellipse([tip_x + 1, yy - 7, tip_x + 6, yy + 3], fill=(176, 150, 80, 255))
        elif i % 13 == 6:  # meadow blossom
            petal = (246, 242, 228, 255) if (i // 13) % 2 == 0 else (250, 222, 104, 255)
            for dx, dy in [(-5, 0), (5, 0), (0, -5), (0, 5), (-4, -4), (4, 4)]:
                draw.ellipse([tip_x + dx - 4, tip_y + dy - 4, tip_x + dx + 4, tip_y + dy + 4], fill=petal)
            draw.ellipse([tip_x - 2, tip_y - 2, tip_x + 2, tip_y + 2], fill=(238, 178, 62, 255))
    save(image, "grass_blades_albedo.png", "alpha")


def puddle_normal() -> None:
    size = 512
    rng = np.random.default_rng(9917)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float64)
    fx, fy = xx / size * 2 - 1, yy / size * 2 - 1
    radius = np.sqrt(fx * fx + fy * fy)
    height = 0.45 * np.sin(radius * 42.0) + 0.3 * fractal_noise(rng, (size, size), 5, 40)
    for _ in range(26):  # raindrop rings
        cx, cy = rng.uniform(-0.8, 0.8, 2)
        rr = np.sqrt((fx - cx) ** 2 + (fy - cy) ** 2)
        height += 0.5 * np.exp(-((rr - rng.uniform(0.03, 0.12)) ** 2) / 0.0008)
    save(height_to_normal(height, 1.7), "puddle_normal.png", "normal")


def cloud_texture() -> None:
    small_w, small_h = 256, 128
    rng = np.random.default_rng(5150)
    density = np.zeros((small_h, small_w), dtype=np.float64)
    yy, xx = np.mgrid[0:small_h, 0:small_w].astype(np.float64)
    for _ in range(110):
        cx = rng.uniform(small_w * 0.08, small_w * 0.92)
        cy = rng.uniform(small_h * 0.25, small_h * 0.72)
        rx = rng.uniform(14, 52)
        ry = rx * rng.uniform(0.4, 0.62)
        density += np.exp(-(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2) * rng.uniform(1.2, 2.6))
    base = Image.fromarray(np.uint8(np.clip(density / max(1e-6, density.max()) * 255, 0, 255)), "L")
    base = base.resize((1024, 512), Image.BICUBIC)
    detail = Image.fromarray(np.uint8(fractal_noise(rng, (512, 1024), 5, 48) * 255), "L").resize((1024, 512), Image.BICUBIC)
    d = np.asarray(base, dtype=np.float64) / 255.0 * 0.78 + np.asarray(detail, dtype=np.float64) / 255.0 * 0.22
    alpha = np.clip((d - 0.18) / 0.55, 0, 1)
    alpha = alpha * alpha * (3 - 2 * alpha)  # smoothstep
    yy2 = np.linspace(0, 1, 512, dtype=np.float64)[:, None]
    shade = 232 - 70 * (1 - yy2) - 38 * d  # brighter tops, greyer bellies
    rgba = np.zeros((512, 1024, 4), dtype=np.uint8)
    rgba[..., 0] = np.clip(shade, 0, 255)
    rgba[..., 1] = np.clip(shade + 4, 0, 255)
    rgba[..., 2] = np.clip(shade + 10, 0, 255)
    rgba[..., 3] = np.uint8(np.clip(alpha * 238, 0, 255))
    save(Image.fromarray(rgba, "RGBA"), "cloud_texture.png", "alpha")


if __name__ == "__main__":
    canopy_textures()
    bark_textures()
    grass_texture()
    puddle_normal()
    cloud_texture()
