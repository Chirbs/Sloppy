# Golden Field — wheat harvest simulation

A native Windows-first Unity 6.7 project for a first-person wheat-farm progression game. The active direction is now a wheat harvest and grain-processing loop rather than the old orchard packing prototype.

## Current playable loop

1. Walk into the starter field and press **E** while aiming at wheat. The first tool cuts one virtual head per action; the field tracks one million harvest units without creating a million GameObjects.
2. Carry the harvest to the intake station, then take it through threshing, cleaning/sorting, and sale. Grain quantities and grade are shown as clear text totals, not a grid inventory.
3. Spend sale proceeds on a hand tool, carrying capacity, a faster thresher, a cleaner, a tractor-mounted combine, and additional acreage; field footprint expands with virtual crop stock.
4. Once bought, the combine can be entered with **E**, driven with **WASD**, steered with the mouse, and used to harvest while crossing the field. Press **E** or **Esc** to exit.
5. Save with **F5**. Upgrade menu: **U**.

## Graphics and assets

The wheat-farm slice uses generated photographic base-color assets for wheat, cultivated soil, wood, concrete, galvanized steel, harvester paint, and tires, plus a wheat-field panorama. Derived normal-map approximations are imported and assigned by an Editor asset postprocessor. These are an art foundation, not proof of finished photorealism: normal maps need artist review, roughness is still scalar per material, and finished machinery/building models, animation, sound, performance profiling, and in-Editor visual review remain. It does not claim GTA V fidelity.

## Open and build

- Open the repository root in Unity Hub using **Unity 6.7 LTS `6000.7.1f1`**.
- Install **Windows Build Support (Mono)** if you plan to build a Windows executable.
- Wait for Package Manager and C# compilation, then open `Assets/Scenes/OrchardShift.unity` and press **Play**.
- Build from **Golden Field → Build Windows x64**. The intended output is `Build/GoldenField.exe`.

## Validation limits

GitHub Actions checks project structure and parses C# syntax. This workspace does not contain Unity Editor, so Unity compilation, Play Mode, Windows player build, Steam integration, and target-PC frame rate have not been verified. Do not distribute this as a finished Steam product until those checks and a full art/gameplay production pass are completed.
