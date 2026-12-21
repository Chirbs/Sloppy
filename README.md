# Golden Acres — interactive farm (Unity port)

A Unity 6 port of the `farm_html` web prototype (Three.js), rebuilt as a
first-person game. The render, world layout and HUD reproduce `farm_html`
one-to-one where the engine allows; the orbit camera becomes pointer-lock
first-person control, orbit click-volumes become proximity + crosshair gaze,
and whole-patch wheat clicks become individual ear gathering.

## Layout

- `farm_html/` — the original web reference (do not edit; the port mirrors it).
- `Assets/Scripts/GoldenAcres/` — the whole game, created at runtime by `GaGame`:
  - `GaData` — landmarks, crop field geometry, terrain height, seeded RNG.
  - `GaWorld` / `GaStructures` / `GaProps` / `GaVegetation` — the farm itself
    (house, barn, windmill, silo, tractor, orchard, wheat field, trees, …),
    ported from `farm_html/src/farm/*.ts` with the same seeded distributions.
  - `GaBreeze` / `GaSky` shaders (`Assets/Shaders/`) — wind sway with the
    prototype's gust/lean maths, and the valley sky dome mapping.
  - `GaPlayer` — first-person controller (pointer-lock look, WASD, sprint,
    jump, terrain follow, push-out collision).
  - `GaHud` / `GaMapArt` / `GaIcons` — the glass HUD of `farm_html`
    (brand, compass, objective, dock, circular minimap, landmark cards,
    map/help dialogs, photo mode), with procedurally painted map textures
    and SDF line icons in place of the Lucide set.
  - `GaSound` — procedural wind, birdsong, chimes and rustle.
  - `GaGame` — bootstrap and game loop: builds everything, animates the
    windmill/barn/gate/tractor/balloon/hay/trough exactly like `world.ts`,
    and wires HUD callbacks, gaze interactions, harvesting and persistence
    (`golden-acres-harvest-v1` in PlayerPrefs).
- `Assets/Scenes/GoldenAcres.unity` — the demo scene: one object with `GaGame`.
  Everything else (camera, lights, HUD canvas, particles) is created in code.

## Controls

- Click the view to take the mouse (pointer lock). **Esc** releases it.
- **WASD** walk, **Shift** sprint, **Space** jump, mouse / arrow keys look.
- Aim at a ripe ear and press **E** or click to gather it.
- Aim at a landmark and press **E** to inspect it; **E** again (or the card
  button) performs its action — open the barn doors, start the tractor, etc.
- **1 / 2** Explore/Harvest modes, **M** map, **H** help, **R** reset view,
  **P** photo mode (click to capture a PNG).

## Open and build

- Open the repository root in Unity Hub using **Unity 6.7 LTS `6000.7.1f1`**.
- Open `Assets/Scenes/GoldenAcres.unity` and press **Play**.
  (Regenerate it any time with **Golden Acres → Build Demo Scene**.)
- Windows build: **Golden Acres → Build Demo Scene** first if needed, then run
  `BuildWindows.bat` with `UNITY_EDITOR` set, or call `GaBuild.BuildWindows`
  from the editor. Output: `Build/GoldenAcres.exe`.

## Validation

- `Tools/validate_csharp.py` — tree-sitter C# parse of every script.
- `Tools/validate_unity_project.py` — package pins, required files, scene and
  build-settings integrity, texture/shader import wiring.

Both need `PYTHONPATH=/tmp/pylibs` in this workspace (tree-sitter is installed
there). This workspace has no Unity Editor, so compilation, Play Mode and the
Windows build have **not** been verified here — first open in the Editor may
surface issues (missing `.meta` files for the new scripts are generated on
import). The mirrored east–west orientation inherited from porting the
right-handed web coordinates into Unity's left-handed space is intentional:
controls, compass and minimap are self-consistent within it.
