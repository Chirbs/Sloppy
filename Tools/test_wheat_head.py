"""Offline checks only; these do not replace a Unity render or play test."""
from pathlib import Path
import hashlib
import shutil
import subprocess
import sys
import tempfile
from PIL import Image

root = Path(__file__).resolve().parents[1]
source = root / 'Tools/SourceArt/wheat_head_source.png'
target = root / 'Assets/Resources/Textures/wheat_head_albedo.png'
image = Image.open(target)
assert image.mode == 'RGBA' and image.size == (512, 1024)
alpha = image.getchannel('A')
assert alpha.getextrema() == (0, 255)
assert alpha.getpixel((0, 0)) == 0 and alpha.getpixel((256, 512)) > 128
# Generation is repeatable and does not mutate the tracked asset during the test.
with tempfile.TemporaryDirectory() as directory:
    temp = Path(directory)
    (temp / 'Tools/SourceArt').mkdir(parents=True)
    shutil.copyfile(source, temp / 'Tools/SourceArt/wheat_head_source.png')
    subprocess.run([sys.executable, str(root / 'Tools/generate_wheat_head.py')], cwd=temp, check=True)
    result = temp / 'Assets/Resources/Textures/wheat_head_albedo.png'
    assert hashlib.sha256(target.read_bytes()).digest() == hashlib.sha256(result.read_bytes()).digest()
# This layout is relied upon by the per-stalk harvest code. These checks are
# intentionally narrow; they do not execute the Unity mesh construction.
strip = (root / 'Assets/Scripts/WheatStrip.cs').read_text(encoding='utf-8')
builder = (root / 'Assets/Scripts/WheatWorldBuilder.cs').read_text(encoding='utf-8')
assert 'private const int StalkVerts = 8;' in strip
assert 'private const int HeadVerts = 20;' in strip
assert 'card < 5' in builder and 'card < 3' in builder
assert 'if (texturedHeads) mesh.SetUVs(0, uvs);' in builder
print('WHEAT_HEAD_OFFLINE_OK: deterministic RGBA cutout and static vertex-layout checks')
