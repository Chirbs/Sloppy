"""Static geometry and asset checks, not a Unity scene or performance test."""
from pathlib import Path
import re
from PIL import Image

root = Path(__file__).resolve().parents[1]
builder = (root / 'Assets/Scripts/WheatWorldBuilder.cs').read_text(encoding='utf-8')
assert 'NearStalksPerBand = 4500' in builder and 'DenseBands = 6' in builder
assert builder.count('bandIndex, stalkCount, FieldWidth, BandDepth') == 2
assert 'bandIndex, FieldWidth, BandDepth, stalkCount,' in builder
assert 'mesh.triangles = new[] { 0, 1, 2, 3, 5, 4 };' in builder
assert 'barn.transform.rotation = Quaternion.Euler(0f, 180f, 0f)' in builder
assert 'new Vector3(-36f, 0f, 33f)' in builder
assert 'new Vector3(-26.2f, 0f, 33f)' in builder
# The barn and grain bin are outside the fence on x = -23.3, and separated.
barn_right = -36 + 14 / 2
bin_left, bin_right = -26.2 - 4.4 / 2, -26.2 + 4.4 / 2
assert barn_right < bin_left and bin_right < -23.3
# 8/20 vertices per plant, plus a hard-bounded near-field increment.
extra_vertices = 6 * (4500 - 1500) * (8 + 20)
assert extra_vertices == 504000
for name in ('barn_red_siding_albedo.jpg', 'barn_red_siding_normal.jpg'):
    with Image.open(root / 'Assets/Resources/Textures' / name) as image:
        assert image.size == (1024, 1024)
obj = (root / 'Assets/Resources/Models/barrel_03.obj').read_text(encoding='utf-8')
assert sum(line.startswith('f ') for line in obj.splitlines()) == 1473
assert len(re.findall(r'^vt ', obj, re.M)) > 0
assert 'mtllib ' not in obj
with Image.open(root / 'Assets/Resources/Textures/barrel_03_mask.png') as image:
    assert image.mode == 'RGBA' and image.size == (1024, 1024)
print('FARM_LAYOUT_STATIC_OK: mesh counts, asset structure and planned clearances')
