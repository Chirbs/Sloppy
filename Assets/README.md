# Golden Acres: open, play, and build

1. In Unity Hub, install **Unity 6.7 LTS `6000.7.1f1`**. Add **Windows Build Support (Mono)** if you want to build a Windows player.
2. Choose **Projects → Add → Add project from disk** and select this repository root (the folder containing `Assets`, `Packages`, and `ProjectSettings`).
3. Wait for all imported assets and scripts to compile. Open `Assets/Scenes/GoldenAcres.unity` and press **Play**.

## Controls

- Click the view to capture the mouse. **WASD** — walk; **Shift** — sprint; **Space** — jump; mouse or arrow keys — look. **Esc** releases the mouse.
- Aim at a ripe wheat ear and press **E** (or click) to gather it, one ear at a time. The objective counter and minimap track progress; reseed when complete.
- Aim at a landmark (house, windmill, barn, silo, tractor, orchard, hay bales, gate, trough, shed, balloon) and press **E** to inspect it; press **E** again for its action.
- **1 / 2** — Explore/Harvest mode; **M** — map; **H** — help; **R** — reset view; **P** — photo mode (click to save a PNG next to the game data files).

## Under the hood

The scene contains a single `Golden Acres` object with `GaGame`, which builds the entire farm, first-person player and HUD at runtime — a faithful Unity port of the `farm_html` web prototype. Regenerate the scene with the **Golden Acres → Build Demo Scene** editor menu if needed.

## Windows build

Run `BuildWindows.bat` (repo root) with `UNITY_EDITOR` pointing at Unity.exe, or use `GaBuild.BuildWindows` from the editor. Output: `Build/GoldenAcres.exe`.
