# Golden Field: open, play, and build

1. In Unity Hub, install **Unity 6.7 LTS `6000.7.1f1`**. Add **Windows Build Support (Mono)** if you want to build a Windows player.
2. Choose **Projects → Add → Add project from disk** and select this repository root (the folder containing `Assets`, `Packages`, and `ProjectSettings`).
3. Wait for all imported assets and scripts to compile. Open `Assets/Scenes/OrchardShift.unity` and press **Play**.

## Controls

- **WASD** — walk; **Shift** — sprint; mouse — look.
- Aim at a wheat strip and press **E** to cut. The first hand tool yields one head per action.
- Aim at a station and press **E**: intake → threshing → cleaning/sorting → sale.
- **U** — farm upgrades; **F5** — save; **Esc** — close the upgrade panel.
- After purchasing the tractor combine, aim at it and press **E** to enter. Drive with **WASD**, turn with the mouse, and press **E** or **Esc** to exit. Crossing wheat cuts it into the combine's virtual hopper.

The starter plot is represented by 20 harvest strips and a virtual stock of one million units. This keeps performance independent of the amount of simulated wheat; it does not instantiate one GameObject per grain. The workshop provides tool, carrying, threshing, cleaning, tractor, and field-stock upgrades. Inventory is shown as named totals, not grid slots.

## Windows build

Use **Golden Field → Build Windows x64** in the Unity menu. The intended output is `Build/GoldenField.exe`. `BuildWindows.bat` can also be used after setting `UNITY_EDITOR` to the installed Unity Editor executable.

The base-color texture set includes derived normal-map approximations, imported by `PhotorealTextureImporter` (skybox textures import as Clamp-wrapped, no mips). UI text and station signs use FiraSans from `Resources/Fonts` (SIL Open Font License, bundled) with a built-in-font fallback. These are not artist-authored PBR maps; roughness is scalar and photorealism has not been verified in-engine. This is still an in-progress Unity game. Repository CI validates project structure and C# syntax, but it does not compile in Unity or certify Play Mode, Windows output, Steam readiness, photorealism, or performance. Verify those in the Editor before calling it a release build.
