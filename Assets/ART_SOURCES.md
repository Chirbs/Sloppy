# External art and technical references

This project targets a realistic wheat farm; first priority is coherent, properly scaled, real-world surfaces, followed by replacing placeholder geometry and checking a player build on target hardware. Static syntax and metadata checks are not a substitute for rendering or profiling in Unity.

## New assets in this revision

- Poly Haven [Wooden Rough Planks](https://polyhaven.com/a/wooden_rough_planks), Rob Tuytel; [mirror](https://github.com/zuujis-cc0/polyhaven-textures-wood-4/tree/main/wooden_rough_planks/1k).
- Poly Haven [Worn Corrugated Iron](https://polyhaven.com/a/worn_corrugated_iron), Dimitrios Savva and Jenelle van Heerden; [mirror](https://github.com/zuujis-cc0/polyhaven-textures-metal/tree/main/worn_corrugated_iron/1k).
- Poly Haven [Leafy Grass](https://polyhaven.com/a/leafy_grass), Charlotte Baglioni; [mirror](https://github.com/zuujis-cc0/polyhaven-textures-ground-and-terrain-3/tree/main/leafy_grass/1k).

All are CC0 per [Poly Haven](https://polyhaven.com/license). The original diffuse and OpenGL normal 1K JPEGs were renamed `_albedo` and `_normal`; no roughness map is currently used. The previous CC0 scanned rocks are documented in both READMEs.

## Requested references reviewed

- `Unity-Technologies/skillsq`: repository URL returned 404; likely typo for [Unity-Technologies/skills](https://github.com/Unity-Technologies/skills). Its lighting reference emphasizes pipeline-specific settings and checking actual rendered results. There is no connected Unity Editor in this environment.
- [adevra/unity-shader-agent-skills](https://github.com/adevra/unity-shader-agent-skills): URP shader guidance; no third-party shader copied in this pass.
- [gamedev-skills/awesome-gamedev-agent-skills](https://github.com/gamedev-skills/awesome-gamedev-agent-skills): Unity development references; not a set of art assets.
- [Besty0728/Unity-Skills](https://github.com/Besty0728/Unity-Skills): Editor automation; not installed or connected in this environment.
- [tea-x-random/unity-game-skills](https://github.com/tea-x-random/unity-game-skills): art-direction guidance highlights replacing prominent placeholders and assessing the whole rendered scene; not a graphics preset.
- [mintdotgg/free-3d-models](https://github.com/mintdotgg/free-3d-models): model catalog; actual files are hosted off GitHub and were not imported here. Check individual suitability before use.
- [lucas-martinic/polyfork-catalog](https://github.com/lucas-martinic/polyfork-catalog): primarily low-poly catalog; not selected for the photoreal barn. Individual models have their own CC BY attribution requirements.
- [TMHSDigital/Free-Game-Dev-Assets](https://github.com/TMHSDigital/Free-Game-Dev-Assets): resource index, not a license grant for linked assets; check each source.
- [madjin/awesome-cc0](https://github.com/madjin/awesome-cc0): index linking Poly Haven, the source used above. Verify each individual asset and its license.

These links are references, not installed dependencies, and not all are applicable assets or compatible presets. Future work: source a realistically detailed licensed barn, vegetation, vehicles and wheat; verify orientation, LODs, materials, performance and licenses in the actual Unity project. GTA V-level visuals and a release-ready game have not been demonstrated.

## Additional scanned props

- [Tool Cart](https://polyhaven.com/a/tool_cart), Savva Zakharov; [1K glTF mirror](https://github.com/zuujis-cc0/polyhaven-models-furniture/tree/main/tool_cart/1k), 29,394 triangles.
- [Tree Stump 01](https://polyhaven.com/a/tree_stump_01), Rob Tuytel; [1K glTF mirror](https://github.com/zuujis-cc0/polyhaven-models-nature-5/tree/main/tree_stump_01/1k), 41,046 triangles.

Both are Poly Haven CC0. Geometry converted from glTF to OBJ and diffuse/normal maps preserved. ARM channels (AO, roughness, metallic) were repacked as a linear URP PNG (metallic R, AO G, inverse roughness A); the stump's glTF metallic factor of zero is applied. One cart and two stumps are currently decorative and non-colliding. Unity import, URP variant availability, texture orientation and real rendering remain unverified.

## Shapespark tree work in progress

`TreePack/tree_1`, `TreePack/tree_2` and their six shared material textures are from Shapespark's [low-poly exterior plants kit](https://github.com/shapespark/shapespark-assets), [CC0 1.0](https://github.com/shapespark/shapespark-assets/blob/master/LICENSE), using [mikemahoney218's Unity conversion](https://github.com/mikemahoney218/tree_models). The upstream GitHub source describes its assets as CC0; original creators' Sketchfab description also states CC0, though the Sketchfab UI lists attribution. Credit is included here regardless. Unity asset GUIDs, prefab filenames and material selection were changed; source prefab geometry and images are unmodified.

Only a small number of trees close to the yard use it. Leaf materials are recreated as double-sided URP Lit cutouts, with procedural fallback for missing assets or invalid bounds. This asset is low-poly/alpha-card foliage, not a photoreal scan; Unity import/render/shader-variant behavior and performance are unverified. Remaining placeholders are not finished, and this branch is intentionally not considered release-ready.

## Original wheat head artwork

The wheat ear cutout in `Assets/Resources/Textures/wheat_head_albedo.png` was generated from `Tools/SourceArt/wheat_head_source.png`, an original AI-generated image made for this project, not a photograph or a third-party scan. `Tools/generate_wheat_head.py` keys the black background and produces the reproducible RGBA asset. Heads use intersecting cards with alpha clipping and wind, preserving the per-stalk vertex layout; they are not fully modeled 3D wheat. Texture appearance, import and shader variants remain unverified in Unity and a player build.

## Tractor with grain cart

* **Tractor with grain cart**, by Kayque Rotondo, from [Agribusiness & Agriculture 3D Props](https://github.com/kayquer/agribusiness-agriculture-3d-props), [source GLB](https://github.com/kayquer/agribusiness-agriculture-3d-props/blob/main/models/tractor_with_grain_cart.glb), [CC0 1.0](https://github.com/kayquer/agribusiness-agriculture-3d-props/blob/main/LICENSE). Low-poly, 2,406 triangles. Source retained in `Tools/SourceArt/tractor_with_grain_cart.glb`. `Tools/convert_grain_cart.py` converts to an OBJ with a deliberately lossy, per-triangle atlas that approximates original vertex colours and source textures. Parked service point only; no transport animation or driving. Unity rendering/import and placement are unverified.

## Barn siding and barrels

* [WoodSiding005](https://ambientcg.com/a/WoodSiding005) by ambientCG, [CC0 1.0](https://docs.ambientcg.com/license/), via [zuujis-cc0 mirror](https://github.com/zuujis-cc0/ambientcg-materials-wood-siding/tree/main/WoodSiding005/1K-JPG). The unchanged 1K color and OpenGL normal JPEGs are named `barn_red_siding_albedo.jpg` and `barn_red_siding_normal.jpg`.
* [Barrel 03](https://polyhaven.com/a/barrel_03) by Serhii Khromov, [Poly Haven CC0](https://polyhaven.com/license), via [zuujis-cc0 mirror](https://github.com/zuujis-cc0/polyhaven-models-containers-and-storage/tree/main/barrel_03/1k). 1,473 triangles; glTF converted to OBJ with UVs and normals; ARM packed to URP metallic/occlusion/smoothness RGBA. Two static instances. Unity import, handedness, material output and performance remain unverified.

## Dynamic time-of-day and weather revision

The continuous clock/weather system uses the following newly imported CC0 assets, all under Poly Haven's [CC0 license](https://polyhaven.com/license):

- [Sparse Grass](https://polyhaven.com/a/sparse_grass), Amal Kumar, via the [CC0 ground-texture mirror](https://github.com/zuujis-cc0/polyhaven-textures-ground-and-terrain-5/tree/main/sparse_grass/2k). The 2K diffuse and OpenGL normal maps are used for the meadow; ARM data was repacked into a 1024×1024 linear mask (G = AO, A = 1 − roughness) so rain can darken the ground and raise its wet smoothness in URP.
- [Stony Dirt Path](https://polyhaven.com/a/stony_dirt_path), eye-candy.xyz, via the same [mirror](https://github.com/zuujis-cc0/polyhaven-textures-ground-and-terrain-5/tree/main/stony_dirt_path/2k). Same diffuse/normal/mask treatment; used for the farm access road.
- [Shrub 02](https://polyhaven.com/a/shrub_02), Rico Cilliers, and [Weed Plant 02](https://polyhaven.com/a/weed_plant_02), Rico Cilliers and Rob Tuytel, via the [CC0 nature-model mirror](https://github.com/zuujis-cc0/polyhaven-models-nature-5/tree/main/shrub_02/2k). The original glTF/`.bin` sources are retained under `Tools/SourceArt/`; `Tools/convert_polyhaven_plants.py` reproducibly converts their geometry (with UVs and normals, no material library) to `shrub_02.obj` (27,254 faces) and `weed_plant_02.obj` (11,116 faces). Runtime diffuse/normal textures are stored beside them. `Tools/test_polyhaven_plants.py` verifies the conversions byte-for-byte offline.

Original procedural assets made for this project (no third-party source):

- Canopy leaf albedo/normal, bark albedo/normal, alpha-tested grass blades, puddle ripple normal and the cloud sprite in `Assets/Resources/Textures/` are generated deterministically by `Tools/generate_own_textures.py`.
- `Assets/Resources/Audio/thunder.wav` is synthesized deterministically (seed 90210) by `Tools/generate_audio_assets.py`: a delayed low rumble with a short crack, played after the lightning flash.
- Rain streaks, splash rings and mist-bank sprites are generated at runtime by `WeatherEffects.cs`; the windmill, bird flock and moving distant tractor are original code-built geometry.

The night sky is blended procedurally in `SkyboxPanoramic.shader` with the `night_blossom` panorama already present in the project. Unity import, shader-variant compilation, texture orientation and rendered results still require checking in the Unity Editor/Play Mode; offline tests do not substitute for that.
