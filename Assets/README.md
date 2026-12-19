# Running Orchard Shift in Unity

1. Install Unity Hub and Unity Editor **6000.0.58f2** (Unity 6.0 LTS).
2. In Unity Hub select **Add project from disk** and choose this repository root (the folder containing `Assets`, `Packages`, and `ProjectSettings`).
3. Let Package Manager install Universal Render Pipeline and UGUI. The editor setup script then creates the URP asset and `Assets/Scenes/OrchardShift.unity` startup scene and adds it to Build Settings.
4. Open that generated scene, press Play, and accept the mouse lock.

Controls: WASD move, mouse look, Shift sprint, E pick/deliver, U workshop, Esc releases mouse, F5 save. The field has 24 collectible fruits per order, a finite basket, and visible wheat. The six campaign regions each use a dedicated 360-degree panorama. Pick fruit by aiming at it, then return to the marked barn to unload; the combine upgrade harvests the wheat patch when approached and activated.

## Windows build

Set `UNITY_EDITOR` to your Unity.exe path and run `BuildWindows.bat`, or use **Orchard Shift / Build Windows x64** in the editor. The generated build is `Build/OrchardShift.exe`. Unity must be installed and activated locally.
