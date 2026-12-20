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
# Parse the exact constants used by the scene builder, then check the footprint
# plan. These checks cannot simulate Unity physics or model import.
def position(pattern):
    match = re.search(pattern + r'\s*=\s*new Vector3\(([-.\d]+)f,\s*([-.\d]+)f,\s*([-.\d]+)f\)', builder)
    assert match, pattern
    return tuple(float(v) for v in match.groups())

def box(name):
    pattern = (r'CreateBox\("' + re.escape(name) +
               r'",\s*new Vector3\(([-.\d]+)f,\s*([-.\d]+)f,\s*([-.\d]+)f\),\s*new Vector3\(([-.\d]+)f,\s*([-.\d]+)f,\s*([-.\d]+)f\)')
    match = re.search(pattern, builder)
    assert match, name
    x, y, z, width, height, depth = map(float, match.groups())
    return (x - width/2, x + width/2, z - depth/2, z + depth/2)

def overlaps(a, b):
    return a[0] < b[1] and a[1] > b[0] and a[2] < b[3] and a[3] > b[2]

barn = position(r'barn\.transform\.position')
combine = position(r'machine\.transform\.position')
# Scope the match so it does not accidentally read the service point's root.
silo_body = builder[builder.index('private void CreateFarmSilo()'):builder.index('// Poly Haven CC0 scans')]
match = re.search(r'root\.transform\.position = new Vector3\(([-.\d]+)f,\s*([-.\d]+)f,\s*([-.\d]+)f\)', silo_body)
assert match
silo = tuple(float(v) for v in match.groups())
barn_rect = (barn[0] - 7, barn[0] + 7, barn[2] - 5, barn[2] + 5)
silo_rect = (silo[0] - 2.2, silo[0] + 2.2, silo[2] - 2.2, silo[2] + 2.2)
field = (-22.5, 22.5, 4, 364)
yard = box('Farm work yard')
road = box('Farm access road')
front = box('Barn access track')
rear = box('Barn rear service lane')
bin_approach = box('Grain bin approach')
assert not overlaps(field, yard) and not overlaps(field, front) and not overlaps(field, road)
assert not overlaps(barn_rect, silo_rect) and not overlaps(barn_rect, rear)
assert overlaps(yard, road) and overlaps(yard, front) and overlaps(front, rear)
assert overlaps(rear, bin_approach) and overlaps(bin_approach, silo_rect)
assert road[2] <= -22 and road[3] >= 364
# Starting machine envelope and forward path are clear of the service collider;
# the existing trigger remains accessible from the open north side of the yard.
combine_rect = (combine[0] - 2.9, combine[0] + 2.9, combine[2] - 2.7, combine[2] + 3.5)
service_rect = (-5.25, 5.25, -11.4, -10.0)
assert not overlaps(combine_rect, service_rect) and 4 < combine[0] < 19
assert 'new Vector3(7f, .7f, 6f)' in builder
# Starting aim remains within the field entrance at z=4 after the slight turn.
game = (root / 'Assets/Scripts/FarmGame.cs').read_text(encoding='utf-8')
assert 'go.transform.position = new Vector3(0f, 0f, -7.5f);' in game
assert 'go.transform.rotation = Quaternion.Euler(0f, -12f, 0f);' in game
import math
assert abs(math.tan(math.radians(12)) * (4 + 7.5)) < 22.5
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
