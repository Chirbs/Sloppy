# Orchard Shift — Unity 6 first-person farm

**The primary game project is now a native Unity 6 LTS + Universal Render Pipeline (URP) Windows game.** Open the repository root in Unity Hub. The previous Godot sorting-screen prototype is being retired from the active build.

The new direction follows the supplied visual reference: a rich, colorful produce-packing hall connected to a walkable orchard. This is an actual first-person 3D world, not a static sorting screen. It includes WASD movement, mouse-look, harvesting, a limited basket, barn delivery, wheat, a visible combine, and a farm workshop.

## Features

- Unity Editor **6000.7.1f1** (Unity 6.7 LTS), URP **17.7.0** and uGUI **2.7.0**, with a generated playable startup scene.
- A 180-delivery season and endless play; persistent local save data.
- Six upgrade paths: basket capacity, walking speed, harvest reach, irrigation payout, combine yield, and orchard expansion.
- Procedural PBR soil and foliage textures, a bright indoor produce hall, fruit trees, sky panorama, and custom-meshed wheat.
- 7,000 low-poly decorative fruit pieces are rendered in GPU-instanced batches rather than as individual draw calls.

See [`Assets/README.md`](Assets/README.md) for how to open, run, and build `Build/OrchardShift.exe`.

## Validation limits

The Unity project structure and build entry point are checked in GitHub Actions. This sandbox does not contain the Unity Editor or a Unity license, so it cannot honestly provide a Unity compile, a rendered in-engine screenshot, or an `.exe`. Open the project in the documented Unity Editor and run it before distributing a build. Visual fidelity and frame rate on the target PC still need hands-on validation; this project does not claim to equal GTA V.
