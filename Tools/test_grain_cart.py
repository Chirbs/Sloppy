"""Offline asset checks; Unity import, scene scale and gameplay require Play Mode."""
from pathlib import Path
import hashlib
import shutil
import subprocess
import sys
import tempfile
import numpy as np
from PIL import Image
import trimesh

root = Path(__file__).resolve().parents[1]
source = root / 'Tools/SourceArt/tractor_with_grain_cart.glb'
obj = root / 'Assets/Resources/Models/grain_cart.obj'
atlas = root / 'Assets/Resources/Textures/grain_cart_albedo.png'
image = Image.open(atlas)
assert image.size == (1024, 1024) and image.mode == 'RGBA'
assert image.getchannel('A').getextrema() == (0, 255)
original = trimesh.load(source, force='scene', process=False)
model = trimesh.load(obj, force='scene', process=False)
assert sum(len(g.faces) for g in model.geometry.values()) == 2406
assert np.allclose(original.bounds, model.bounds, atol=1e-5)
text = obj.read_text(encoding='utf-8')
assert text.count('\nvt ') == 2406 * 3
builder = (root / 'Assets/Scripts/WheatWorldBuilder.cs').read_text(encoding='utf-8')
assert 'Models/grain_cart' in builder and 'new Vector3(7f, .7f, 6f)' in builder
assert 'CreateStation(' not in builder and 'CreateSilo(' not in builder
logic = (root / 'Assets/Scripts/FarmGame.cs').read_text(encoding='utf-8')
for action in ('FarmStationKind.Market', 'FarmStationKind.Cleaner', 'FarmStationKind.Thresher'):
    assert action in logic
with tempfile.TemporaryDirectory() as directory:
    temp = Path(directory)
    (temp / 'Tools/SourceArt').mkdir(parents=True)
    (temp / 'Assets/Resources/Models').mkdir(parents=True)
    (temp / 'Assets/Resources/Textures').mkdir(parents=True)
    shutil.copyfile(source, temp / 'Tools/SourceArt/tractor_with_grain_cart.glb')
    subprocess.run([sys.executable, str(root / 'Tools/convert_grain_cart.py')], cwd=temp, check=True)
    for reference, relative in ((obj, 'Assets/Resources/Models/grain_cart.obj'),
                                (atlas, 'Assets/Resources/Textures/grain_cart_albedo.png')):
        assert hashlib.sha256(reference.read_bytes()).digest() == hashlib.sha256((temp / relative).read_bytes()).digest()
print('GRAIN_CART_OFFLINE_OK: reproducible atlas, source bounds and static service checks')
