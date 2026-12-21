# Golden Field — wheat harvest simulation

A native Windows-first Unity 6.7 project for a first-person wheat-farm progression game. The active direction is a wheat harvest and grain-processing loop rather than the old orchard packing prototype: a full run from one head per press to combine passes worth hundreds of thousands of units, sized for roughly three hours of play.

## The full loop

1. **Harvest by hand.** Walk into the starter field and press (or hold) **E** while aiming at wheat. The first tool cuts one virtual head per action, the sickle in view swings on every stroke, golden flecks and a floating **+N** counter rise from the cut, and the strip under the crosshair thins stalk by stalk — each stalk sinks out of sight as it is gathered, with cut stubble left behind. The field tracks one million (and later many millions) of harvest units without creating a GameObject per grain.
2. **Process.** Carry the harvest to the intake station and take it through threshing and cleaning. Both stations auto-process over time once unlocked, and pressing **E** adds a manual burst. Grain quantities and grade are shown as clear text totals, not a grid inventory.
3. **Sell and contract.** Sale at the market pays per unit scaled by grade, and each delivered grade counts toward the active supply contract (six named contracts, then an endless free market). Completing the sixth contract triggers the victory state; play can continue afterwards.
4. **Upgrade.** The shop (**U**) sells six upgrade lines — hand tool, carrying cart, thresher, cleaner, combine, field expansion — with eight to nine affordability-ranked levels each. The economy ramps from `1 unit/action` at the start to combine rates of `4500 → 72000 units/s` across six combine levels.
5. **Sow again.** Once a field is empty, seeds are sold at half a coin per missing head, and the **ПОСЕВ** button re-sows. Field expansions grow the plot from 20 to 80 strips.
6. **Combine.** After purchase, aim at the combine and press **E** to enter; drive with **WASD**, steer with the mouse, harvest by crossing wheat, and unload by pulling the nose into the intake station's unloading zone (the machine creeps forward while it empties its bunker). **E** exits.

Title screen, pause menu (with volume/sensitivity settings, manual save, new game, quit), and victory screen surround the run. Saves are versioned (`WheatHarvest.Save.v2` with v1 migration, including the per-strip stock) and autosave every 30 seconds, within 5 seconds of a cut, and on application quit/pause.

## World and presentation

- **Environment**: a fenced strip field with a soil ground plane, work yard and access road, barn, tree lines, hay bales and crates, fuel/water barrels, a pond, rolling hills on the horizon, power lines with catenary wires, drifting volumetric-look cloud billboards, and ~700 rejection-sampled grass tufts, under the measured golden-hour sun/sky alignment from the graphics pass.
- **Wind and life**: the wheat uses `Custom/WindLit` (a URP `Lit` copy with a procedural stalk sway in `WheatWind.hlsl`); trees, grass and stubble use `Custom/WindLitSoft` with a per-material strength. The stalks also **part around whoever walks or rides through them** (global shader uniform fed from the camera). Clouds drift, the pond shimmers over a scrolling procedural ripple texture, ~55 golden dust motes hang in the low sun, three butterflies wander the meadow, an additive sun glare sits at the panorama's sun, the header reel and station drums spin, and combine engine/station loops are spatial audio.
- **Sound of the field**: procedural footsteps with pitch jitter while walking, and a loopable wheat-rustle bed whose level follows whether you (or the combine) are standing in the crop.
- **Harvest feedback**: every cut spawns a debris burst, a floating **+N** counter, and a sickle swing; the combine throws chaff from its header; sowing scatters seed bursts. The sickle grows with the tool upgrade and turns gold at level 5+, while its swing cadence slows as the blade gets heavier (keeping hand throughput below the combine).
- **Per-stalk field state**: each strip keeps its own stock (persisted in the save), thins its stalk mesh stalk-by-stalk as stock drops, re-tints its ground from wheat to cut soil, and swaps to stubble when empty. Sowing replants strips from the near edge by rebuilding the deterministic seed-based meshes.
- **Audio**: twelve procedural WAV clips (`Tools/generate_audio_assets.py`, re-runnable) cover harvest, deposit, thresh, clean, sale, upgrades, sowing, victory, ambience, birdsong, and the engine loop. Master volume lives in settings.
- **Build safety**: `Skybox/Panoramic` is vendored into `Assets/Shaders/`, and `Custom/WindLit`, the skybox, URP Lit, and URP Unlit are listed in `m_AlwaysIncludedShaders`, because runtime `Shader.Find` results are stripped from builds otherwise.

The graphics foundation (URP post-processing, sun/sky match, texture set, FiraSans UI) is from the earlier graphics overhaul and still stands: it is an art foundation, not proof of finished photorealism, and this workspace has no Unity Editor to confirm the visual result.

## Open and build

- Open the repository root in Unity Hub using **Unity 6.7 LTS `6000.7.1f1`**.
- Install **Windows Build Support (Mono)** if you plan to build a Windows executable.
- Wait for Package Manager and C# compilation, then open `Assets/Scenes/OrchardShift.unity` and press **Play**.
- Build from **Golden Field → Build Windows x64**. The intended output is `Build/GoldenField.exe`.

## Validation limits

`Tools/validate_unity_project.py` (structure, metas, scene/bootstrap integrity) and `Tools/validate_csharp.py` (tree-sitter C# parse of all 25 scripts) pass, and a Roslyn parse of the scripts passed earlier; cross-references between the gameplay scripts were additionally grep-verified. This workspace does not contain Unity Editor, so The user confirmed an earlier revision compiled and entered Play Mode, but this revision has not been tested in Unity here. Windows player build, Steam integration, target-PC frame rate, shader behavior, and the visual/audio results remain unverified. Sowing regrows strips by rebuilding their meshes, which may hitch for a few frames on large fields; first-person tool pose is tuned by eye and may need a nudge in the Editor. Do not distribute this as a finished Steam product until those checks and a full playthrough are completed.

## Graphics verification note

The texture import metadata was corrected to request Texture2D for the material textures; the editor importer also enforces this setting. Unity must reimport the assets. Soil and wheat tiling, hay, cloud opacity, and camera SMAA were adjusted, but their appearance and performance have not been verified in Unity for this change. The user previously confirmed an earlier version entered Play Mode; this is not verification of this graphics revision or a completed release. Check the Unity Console for missing texture or skybox warnings, and test Play Mode and a player build.

## Movement and visuals — latest revision

Walking uses acceleration and deceleration, distance-based footsteps and reduced camera bob; both Shift keys sprint. The sickle uses a curved procedural blade and wheat meshes use narrower, tapered shapes, while keeping the existing per-stalk harvest layout. These are incremental changes, not GTA V-level assets. This revision has not been compiled or play-tested in Unity; movement feel, harvesting visuals, shader appearance, player builds and performance still need Editor and player testing.

## Scanned environment assets

Two CC0 Poly Haven scans, Rock 07 (Jenelle van Heerden) and Rock 09 (Jenelle van Heerden), are used for a small set of non-colliding scenery rocks. Sources: https://polyhaven.com/a/rock_07 and https://polyhaven.com/a/rock_09; CC0 terms: https://polyhaven.com/license. The 1K glTF models and diffuse/OpenGL normal maps were obtained from the public [Poly Haven mirror](https://github.com/zuujis-cc0/polyhaven-models-nature-5), and the geometry was converted to OBJ; runtime URP materials use those two maps, not the original packed roughness map. Rock 07 has 14,844 triangles and Rock 09 has 12,416 triangles per instance.

The barn remains a procedural structure with added gables and door framing; it is not a downloaded photoreal building. This change has not been checked in Unity: OBJ import, normals, UVs, visual scale, performance, collision, and Windows builds still need verification. These incremental changes do not achieve GTA V-level graphics.

## Farm materials and source notes

The barn siding uses [Wooden Rough Planks](https://polyhaven.com/a/wooden_rough_planks) by Rob Tuytel; its roof uses [Worn Corrugated Iron](https://polyhaven.com/a/worn_corrugated_iron) by Dimitrios Savva and Jenelle van Heerden; the hills use [Leafy Grass](https://polyhaven.com/a/leafy_grass) by Charlotte Baglioni. These Poly Haven assets are [CC0](https://polyhaven.com/license), obtained as 1K diffuse and OpenGL normal JPEGs through the public zuujis-cc0 GitHub mirrors. Their roughness maps are not used: smoothness is a scalar. The road has a separate texture scale.

This is a material pass, not a replacement for the procedural barn, trees, wheat and vehicle meshes. Runtime visuals, texture orientation, normal maps and performance have not been verified in the Unity Editor or a player build for this revision; photorealism and release readiness remain unproven. See `Assets/ART_SOURCES.md` for the external references reviewed and remaining work.

## Scanned farm props

Two additional CC0 Poly Haven props are placed in the yard: [Tool Cart](https://polyhaven.com/a/tool_cart) by Savva Zakharov (29,394 triangles) and [Tree Stump 01](https://polyhaven.com/a/tree_stump_01) by Rob Tuytel (41,046 triangles per instance). The 1K glTF geometry was converted to OBJ, and diffuse/normal maps are used. Its ARM map is repacked to a linear URP mask: metallic in R, occlusion in G, inverse roughness in A. Tree stump metallic is zero per its glTF material. The barn door now uses textured wood rather than a flat color.

These models are static, decorative and have no collision or LODs; their import, UVs, shading, shader variants, lighting, performance, placement and gameplay have not been verified in the Unity Editor or a built player. They do not replace the barn, vehicles, wheat or tree placeholders, and do not establish GTA V-level graphics or release readiness.

## Tree model work in progress

Up to twelve trees near the yard use two variants from Shapespark's [low-poly exterior plants kit](https://github.com/shapespark/shapespark-assets) (CC0) through [mikemahoney218's Unity conversion](https://github.com/mikemahoney218/tree_models). FBX and prefab references were remapped to new GUIDs, and leaf alpha textures are assigned to double-sided URP cutout materials at runtime. Remaining distant trees and any failed imports use the original procedural fallback. This is an incremental change, not a photoreal or final forest; the tree has no wind animation, authored LOD, or gameplay collision.

Unity 6 import, orientation, placement, leaf transparency, build shader variants, shadows and frame rate have not been tested for this revision. The repository validators check static files and C# syntax only. The barn, crop and vehicle geometry still need substantial work; no release or GTA V-quality visual claim is made.

## Wheat head work in progress

The wheat heads use three intersecting alpha-cutout cards with an original AI-generated wheat-ear image; the retained five-quad vertex layout preserves the existing per-stalk harvest state, with two degenerate quads per head. If the texture is unavailable, the previous geometric heads are used. The original generated image is in `Tools/SourceArt/wheat_head_source.png`, and `python3 Tools/generate_wheat_head.py` regenerates the cutout (Pillow required). It is AI-generated art, not a botanical photograph or a scanned 3D asset.

`python3 Tools/test_wheat_head.py` checks reproducibility, image alpha and static layout assumptions; it does not execute the game. This revision still requires Unity compilation, Play Mode tests of harvesting/sowing and visuals, plus player-build shader variant and performance checks. It is an incremental prototype, not verified photorealism or release quality.

## Grain cart and farm setting (work in progress)

The four prototype processing boxes and primitive silos have been replaced with one parked tractor and grain cart. Aim at the cart service point and press **E**: first deposit carried wheat; subsequent presses sell ready grain or speed the processing stages. Existing automatic processing and saves remain in place. The combine unload trigger is at the cart. The continuous surrounding ground now uses the existing CC0 leafy-grass material rather than bare soil; fields, yard and access road retain their own surfaces.

The parked model is Kayque Rotondo's CC0 **Tractor with grain cart**, a low-poly asset, not a photoreal scan or a drivable transport vehicle. Its glTF vertex colours and small source textures are baked approximately to an OBJ texture atlas by `Tools/convert_grain_cart.py`; requirements are in `Tools/requirements-models.txt`. `python3 Tools/test_grain_cart.py` checks the conversion and a few structural assumptions offline. The asset, material, interaction zones, save compatibility, game balance and scene appearance have not been verified in Unity or a player build; the wider environment and release-quality visuals remain unfinished.

## Farm reference pass (in progress)

The reference-inspired exterior now has a red weathered siding material on the procedural barn, framed doors and windows, roof fascia, an exterior collision hull and corrected gable winding. The barn is positioned beside the field and faces the starting approach. A decorative corrugated grain bin with a conical roof and ladder stands by the barn; it does not act as a factory. Two primitive barrels were replaced with Poly Haven's CC0 `barrel_03` mesh and PBR maps. The first six wheat strips each contain 4,500 individually represented stalks instead of 1,500; the remaining strips stay at 1,500, preserving each strip's existing harvest and regrowth layout. Grass tufts are more numerous.

`python3 Tools/test_farm_layout.py` checks source assets, static counts and planned footprint clearances, not the running scene. These are unverified scene changes, not a match to the reference or a completed photoreal game. They need Unity import, material/normal-map and shader checks, camera and collision inspection, harvesting/regrowth tests, and performance profiling (particularly dense wheat and extra scenery). The held implement, transport vehicle, barn, field and wider landscape still require substantial visual work.

## Farm layout

The field begins at z=4 and expands north; its south end is left open for machinery. The farmyard sits immediately south, with the parked combine on the east side facing the field and the grain-cart unloading point on the west/centre side. A north–south access lane follows the east field boundary through the maximum expansion length. The barn faces the yard on the west; a dirt track branches from the yard to its doors, continues round its west side and reaches the grain bin behind it. Hay and tools are grouped near the barn, and the pond remains outside the east lane. Vegetation placement avoids the yard, tracks and buildings.

The cart is still static and the grain bin is decorative; this is not a complete simulation of a working farm. `python3 Tools/test_farm_layout.py` checks the planned footprints and connections only. Unity Play Mode must still verify spawn, the combine's clearance and unloading trigger, interaction and camera sightlines, road/terrain appearance, imported asset scales, and performance.


## Dynamic time and weather

The atmosphere is no longer a set of instant lighting snapshots. A continuous 24-hour clock drives keyframed sun/moon direction, sky tint, fog, ambient light, exposure and procedural sky blending from dawn through night; weather continuously blends cloud cover, rain, mist, wind, wet soil, puddles, lightning and audio ambience. Presets are bookmarks in the same flowing system: **T** glides the clock to the preset hour and eases its weather/grade, **B** cycles Auto/Clear/Mist/Overcast/Rain/Storm/AfterRain, **N** pauses or resumes time, **O** cycles clock speed, and **,** / **.** scrub by one hour. **V** still cycles camera filters and **H** the agrotech overlay. Time, weather mode and speed persist in `PlayerPrefs` alongside the existing preset/filter settings; gameplay saves are unchanged.

Live weather reaches the whole scene: wheat/soft-vegetation wind uniforms, the windmill fan, cloud drift and darkening, camera-volume rain streaks, ground splash rings, mist banks, wet/darkened ground with packed CC0 roughness/AO masks, growing transparent puddles with animated ripple normals, delayed thunder after lightning flashes, bird activity, distant-tractor motion and synthesized wind audio. Ground, road and scanned shrub/weed assets are Poly Haven CC0; canopy, bark, grass, puddle, cloud and thunder assets are original deterministic generators. See `Assets/ART_SOURCES.md` for licences and conversion details.

Validation for this revision is offline only in this workspace: `validate_unity_project.py`, `validate_csharp.py` (25 scripts), `test_farm_layout.py`, `test_wheat_head.py`, `test_grain_cart.py` and `test_polyhaven_plants.py` pass. Unity compilation, Play Mode behaviour, shader variants, texture orientation and performance still need checking in Unity 6.7 LTS `6000.7.1f1`; do not treat the dynamic atmosphere as visually verified until that is done.
