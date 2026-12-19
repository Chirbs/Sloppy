# Open and build Orchard Shift with Unity Hub (Unity 6.7)

1. Open **Unity Hub → Installs → Install Editor**. Select **Unity 6.7 LTS, `6000.7.1f1`**. In Modules, install **Windows Build Support (Mono)** and **Windows Build Support (IL2CPP)** so either desktop backend is available.
2. In **Unity Hub → Projects → Add → Add project from disk**, select this repository's **root folder** — the one containing `Assets`, `Packages`, and `ProjectSettings`. Do not select a Godot file or a subfolder.
3. Open the project using **6000.7.1f1**. Let Package Manager resolve URP **17.7.0** and uGUI **2.7.0**, then wait for script compilation. On first editor load, the setup script generates the URP asset and `Assets/Scenes/OrchardShift.unity`, and adds the scene to Build Settings.
4. Open `Assets/Scenes/OrchardShift.unity` and press **Play**. Controls: WASD move, mouse look, Shift sprint, E pick/deliver, U workshop, Esc release mouse, F3 performance monitor, F5 save.
5. To produce the Windows executable, use the Unity menu **Orchard Shift → Build Windows x64**. The result is `Build/OrchardShift.exe` in the repository root. Alternatively, set `UNITY_EDITOR` in Windows to the full path to the installed `Unity.exe` and run `BuildWindows.bat`.

The project contains 24 pickable fruits per order, a limited basket and barn drop-off. Wheat is harvested by looking at the marked patch and pressing E after purchasing the combine. This repository's CI checks project structure and C# syntax; it does **not** run the Unity Editor or certify the generated scene or executable. On first open, wait for import/compilation to finish and verify Play Mode locally before distributing the build.
