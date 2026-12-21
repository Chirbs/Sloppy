# Golden Acres

Golden Acres is a Three.js farm inspired by the supplied screenshots. Its landmarks are modeled in 3D, with a distant valley backdrop, warm evening light, and a wind-swept wheat field.

## Run it

```sh
npm install
npm run dev
```

Run `npm run build` for a production build.

## Explore the farm

- Drag to orbit, scroll or pinch to zoom, and right-drag to pan. Arrow keys orbit the camera, and `R` restores the opening view.
- Click wheat to collect a sheaf. All 24 patches can be harvested, and progress is saved in the current browser.
- Click a landmark to inspect and operate it. Use the map (`M`) to find landmarks and move the camera to them.
- Open photo mode (`P`) to capture a clean PNG from the current camera. Press `Esc` to exit.

WebGL 2 is required for the live 3D view. The illustrated preview, map, and harvest controls remain available if WebGL is unavailable.