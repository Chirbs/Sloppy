# Golden Field — wheat harvest simulation

A native Windows-first Unity 6.7 project for a first-person wheat-farm progression game. The active direction is now a wheat harvest and grain-processing loop rather than the old orchard packing prototype.

## Current playable loop

1. Walk into the starter field and press **E** while aiming at wheat. The first tool cuts one virtual head per action; the field tracks one million harvest units without creating a million GameObjects.
2. Carry the harvest to the intake station, then take it through threshing, cleaning/sorting, and sale. Grain quantities and grade are shown as clear text totals, not a grid inventory.
3. Spend sale proceeds on a hand tool, carrying capacity, a faster thresher, a cleaner, a tractor-mounted combine, and additional acreage; field footprint expands with virtual crop stock.
4. Once bought, the combine can be entered with **E**, driven with **WASD**, steered with the mouse, and used to harvest while crossing the field. Press **E** or **Esc** to exit.
5. Save with **F5**. Upgrade menu: **U**.

## Graphics and assets

The wheat-farm slice uses generated photographic base-color assets for wheat, cultivated soil, wood, concrete, galvanized steel, harvester paint, and tires, plus a wheat-field panorama. Derived normal-map approximations are imported and assigned by an Editor asset postprocessor.

The rendering setup was overhauled in-repo (hand-edited serialized assets, not Editor-verified):

- **Post-processing is wired up**: the URP renderer referenced no `PostProcessData`, so bloom/tonemapping never ran at runtime. It now points at the package default, and `Assets/DefaultVolumeProfile.asset` carries ACES tonemapping, color adjustments, bloom, vignette, and a screen-space ambient-occlusion override (with the matching SSAO renderer feature added to `OrchardUniversalRenderer.asset`).
- **URP asset tuning**: 4 shadow cascades over 120 m, soft shadows on, 4096 main-light shadowmap, HDR color grading, and prefiltering flags aligned; every quality tier in `QualitySettings.asset` now references the URP asset so switching tiers can no longer drop the project onto the built-in pipeline.
- **Sun/sky alignment**: the panorama's sun position was measured and the skybox rotation plus directional-light direction now match it; ambient and fog colors were retinted toward the panorama's sky and horizon readings.
- **Textures**: `wheat_albedo.jpg` was made seamless (edge wrap difference ~0.23 → 0.0), and the derived normal maps were regenerated with ~2.5x stronger gain (`Tools/generate_texture_normals.py`), with `_BumpScale` raised to match. Skybox import metas use Clamp wrap as `PhotorealTextureImporter` specifies.
- **Fonts**: UI and station signs load FiraSans (OFL, in `Assets/Resources/Fonts/`) with a fallback to the built-in font. Station signs face the player start and are mounted on boards.

These are an art foundation, not proof of finished photorealism: normal maps are derived from albedo, roughness is still scalar per material, and finished machinery/building models, animation, sound, performance profiling, and in-Editor visual review remain. It does not claim GTA V fidelity.

## Open and build

- Open the repository root in Unity Hub using **Unity 6.7 LTS `6000.7.1f1`**.
- Install **Windows Build Support (Mono)** if you plan to build a Windows executable.
- Wait for Package Manager and C# compilation, then open `Assets/Scenes/OrchardShift.unity` and press **Play**.
- Build from **Golden Field → Build Windows x64**. The intended output is `Build/GoldenField.exe`.

## Validation limits

GitHub Actions checks project structure and parses C# syntax (a Roslyn parse of the scripts also passes outside CI; semantic errors would still require Unity's assemblies). This workspace does not contain Unity Editor, so Unity compilation, Play Mode, Windows player build, Steam integration, target-PC frame rate, and the visual result of the serialized graphics changes above have not been verified. Do not distribute this as a finished Steam product until those checks and a full art/gameplay production pass are completed.
