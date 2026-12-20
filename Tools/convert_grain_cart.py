"""Bake the CC0 glTF tractor's vertex colours and textures into one OBJ atlas.

Requires numpy, Pillow and trimesh. The small per-triangle atlas is deliberately
lossy; it preserves the asset's original palette rather than adding PBR detail.
Run from the project root. Original model is kept under Tools/SourceArt.
"""
from pathlib import Path
import numpy as np
from PIL import Image
import trimesh

source = Path('Tools/SourceArt/tractor_with_grain_cart.glb')
model = Path('Assets/Resources/Models/grain_cart.obj')
texture = Path('Assets/Resources/Textures/grain_cart_albedo.png')
scene = trimesh.load(source, force='scene', process=False)
triangles = sum(len(scene.geometry[scene.graph[node][1]].faces) for node in scene.graph.nodes_geometry)
cell = 16
columns = 64
width = height = 1024
if triangles > columns * (height // cell):
    raise ValueError("Source exceeds the atlas capacity")
atlas = np.zeros((height, width, 4), dtype=np.uint8)
lines = ['# Kayque Rotondo, CC0; baked per-triangle atlas', 'o GrainCart']
faces = []
index = 1
# Rasterise the full tile, clamping the barycentric weights outside its triangle
# to extend edges and limit bilinear/mipmap bleeding.
grid_x, grid_y = np.meshgrid((np.arange(cell) - 2) / 11, (np.arange(cell) - 2) / 11)
a = np.clip(grid_x, 0, 1); b = np.clip(grid_y, 0, 1)
total = np.maximum(1, a + b); a /= total; b /= total
weights = np.stack((1 - a - b, a, b), axis=-1)
for node in scene.graph.nodes_geometry:
    transform, name = scene.graph[node]
    mesh = scene.geometry[name]
    vertices = trimesh.transform_points(mesh.vertices, transform)
    attrs = mesh.visual.vertex_attributes
    colors = np.asarray(attrs['color'])
    if colors.shape[1] > 3: colors = colors[:, :3]
    uv = np.asarray(attrs['uv']) if 'uv' in attrs else np.zeros((len(vertices), 2))
    mat = mesh.visual.material
    tex = mat.baseColorTexture
    tex = np.asarray(tex.convert('RGB')) / 255.0 if tex is not None else None
    for face in mesh.faces:
        f = np.asarray(face, dtype=int)
        tile = (index - 1) // 3
        x, y = (tile % columns) * cell, (tile // columns) * cell
        linear_color = np.maximum(0, np.minimum(1, weights @ colors[f]))
        if tex is not None:
            uvs = weights @ uv[f]
            tx = (np.floor((uvs[..., 0] % 1) * tex.shape[1]).astype(int)) % tex.shape[1]
            ty = (np.floor(((1 - uvs[..., 1]) % 1) * tex.shape[0]).astype(int)) % tex.shape[0]
            sampled = tex[ty, tx]
            sampled = np.where(sampled <= .04045, sampled / 12.92, ((sampled + .055) / 1.055) ** 2.4)
            linear_color *= sampled
        rgb = np.where(linear_color <= .0031308, linear_color * 12.92, 1.055 * linear_color ** (1/2.4) - .055)
        atlas[y:y+cell, x:x+cell, :3] = np.uint8(np.clip(rgb * 255, 0, 255))
        atlas[y:y+cell, x:x+cell, 3] = 255
        # OBJ V is bottom-up; PNG row zero is top-down.
        for v in vertices[f]: lines.append('v %.7f %.7f %.7f' % tuple(v))
        for px, py in ((2, 2), (13, 2), (2, 13)):
            lines.append('vt %.8f %.8f' % ((x + px + .5) / width, 1 - (y + py + .5) / height))
        faces.append('f %d/%d %d/%d %d/%d' % (index, index, index+1, index+1, index+2, index+2))
        index += 3
model.write_text('\n'.join(lines + faces) + '\n', encoding='utf-8')
Image.fromarray(atlas, 'RGBA').save(texture, optimize=True)
print(f'{triangles} faces; atlas {width}x{height}')
