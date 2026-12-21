import * as T from 'three';
import { FARM, random } from './data';
import type { Mats } from './art';
import { batch, beam, box, cylinder, facade, group, mesh, pole, roofPanel, standard, topQuad, V } from './mesh';

function windowAt(parent: T.Object3D, m: Mats, x: number, y: number, z: number, w: number, h: number, options: { shutters?: boolean; light?: T.Material; side?: number } = {}) {
  const frame = group(parent, x, y, z);
  frame.rotation.y = options.side ?? 0;
  const t = 0.084;
  box(frame, m.dark, w + 0.15, h + 0.15, 0.082, 0, 0, 0);
  box(frame, options.light || m.warmGlass, w - 0.06, h - 0.06, 0.082, 0, 0, 0.049);
  for (const side of [-1, 1]) {
    box(frame, m.trim, t, h + t, 0.113, side * w * 0.5, 0, 0.063);
    box(frame, m.trim, w + t, t, 0.13, 0, side * h * 0.5, 0.064);
    if (options.shutters) {
      box(frame, m.shutters, w * 0.33, h + 0.09, 0.11, side * w * 0.69, 0, 0.055);
      for (let row = 0; row < 9; row++) box(frame, m.timber, w * 0.281, 0.023, 0.018, side * w * 0.69, (row - 4) * h * 0.103, 0.12);
    }
  }
  box(frame, m.trim, 0.039, h, 0.064, 0, 0, 0.101);
  box(frame, m.trim, w, 0.039, 0.064, 0, 0, 0.101);
  box(frame, m.faded, w + 0.20, 0.084, 0.21, 0, -h / 2 - 0.055, 0.078);
  return frame;
}

function lantern(parent: T.Object3D, m: Mats, x: number, y: number, z: number, glow = m.lamp) {
  box(parent, m.metal, 0.23, 0.064, 0.23, x, y - 0.139, z);
  box(parent, glow, 0.148, 0.232, 0.148, x, y, z);
  cylinder(parent, m.metal, 0.076, 0.16, 0.10, x, y + 0.157, z, 4).rotation.y = Math.PI * 0.25;
  for (const a of [-1, 1]) for (const b of [-1, 1]) box(parent, m.metal, 0.021, 0.24, 0.021, x + a * 0.085, y, z + b * 0.085);
  beam(parent, m.metal, V(x, y + 0.213, z), V(x, y + 0.26, z - 0.19), 0.035);
}

function bricks(parent: T.Object3D, m: Mats, x: number, y: number, z: number, w: number, d: number, rows: number) {
  for (let r = 0; r < rows; r++) {
    const h = 0.145;
    const yy = y + r * h;
    box(parent, m.darkStone, w + 0.005, h - 0.008, d + 0.006, x, yy, z);
    for (let k = 0; k < 3; k++) {
      const offset = r % 2 === 0 ? 0.012 : -0.012;
      box(parent, m.brick, w / 3 - 0.018, h - 0.025, d + 0.025, x + (k - 1) * w / 3 + offset, yy + 0.005, z);
    }
  }
  box(parent, m.stone, w + 0.13, 0.12, d + 0.12, x, y + rows * 0.145, z);
  box(parent, m.dark, w * 0.67, 0.075, d * 0.67, x, y + rows * 0.145 + 0.078, z);
}

function fascia(parent: T.Object3D, m: Mats, points: readonly (readonly [number, number])[], front: number, back: number, w = 0.10) {
  for (const z of [front, back]) for (let i = 0; i < points.length - 1; i++) {
    const [[x1, y1], [x2, y2]] = points.slice(i, i + 2);
    beam(parent, m.trim, V(x1, y1 - 0.08, z), V(x2, y2 - 0.08, z), w, 0.145);
  }
}

function foundation(parent: T.Object3D, m: Mats, w: number, d: number, z: number) {
  box(parent, m.darkStone, w, 0.36, d, 0, 0.19, z);
  const rng = random(401);
  for (let i = 0; i < Math.floor(w * 2.7); i++) for (let r = 0; r < 2; r++) {
    const x = -w * 0.5 + 0.19 + i * 0.37 + (r * 0.13);
    const stone = box(parent, i % 4 ? m.stone : m.darkStone, 0.31 + rng() * 0.052, 0.11 + rng() * 0.057, 0.12, x, 0.105 + r * 0.15, z + d * 0.50);
    stone.rotation.z = (rng() - 0.5) * 0.12;
  }
}

export function makeHouse(scene: T.Scene, m: Mats) {
  const { x, z } = FARM.house;
  const root = group(scene, x, 0, z);
  root.rotation.y = -0.17;
  const fixed = group(root);
  const light = m.warmGlass.clone();
  const porchLamp = m.lamp.clone();
  const w = 8.0;
  const d = 6.05;
  const eave = 5.0;
  const gable = 7.07;
  foundation(fixed, m, w + 0.13, d + 0.05, 0);
  const front = [[-w * 0.5, 0.35], [w * 0.5, 0.35], [w * 0.5, eave], [0, gable], [-w * 0.5, eave]] as const;
  facade(fixed, m.cream, front, d / 2);
  facade(fixed, m.cream, front, -d / 2);
  for (const side of [-1, 1]) {
    box(fixed, m.cream, 0.22, eave - 0.35, d, side * (w / 2 - 0.105), (eave + 0.35) / 2, 0);
    for (const end of [-1, 1]) box(fixed, m.trim, 0.16, eave - 0.25, 0.16, side * w / 2, eave / 2 + 0.11, end * d / 2);
    for (const pos of [-1.47, 1.5]) {
      windowAt(fixed, m, side * (w / 2 + 0.026), 1.60, pos, 0.76, 1.12, { side: side * Math.PI / 2, light });
      windowAt(fixed, m, side * (w / 2 + 0.026), 4.0, pos, 0.78, 1.07, { side: side * Math.PI / 2, light });
    }
  }
  const slopes = [[-4.37, 4.94], [0, 7.23], [4.37, 4.94]] as const;
  roofPanel(fixed, m.roof, slopes[0], slopes[1], d + 0.85);
  roofPanel(fixed, m.roof, slopes[1], slopes[2], d + 0.85);
  fascia(fixed, m, slopes, d / 2 + 0.43, -d / 2 - 0.43, 0.14);
  beam(fixed, m.metal, V(0, 7.25, -3.48), V(0, 7.25, 3.46), 0.105);
  bricks(fixed, m, 2.16, 5.62, -1.42, 0.66, 0.78, 13);

  const porchDepth = 2.04;
  const porchZ = d / 2 + porchDepth / 2 - 0.01;
  const porchFront = d / 2 + porchDepth;
  box(fixed, m.timber, 9.35, 0.31, porchDepth, 0.13, 0.32, porchZ);
  for (let i = 0; i < 39; i++) box(fixed, i % 4 ? m.timber : m.faded, 0.224, 0.061, porchDepth, -4.46 + i * 0.24, 0.485, porchZ);
  const a = 4.85;
  const b = 4.05;
  topQuad(fixed, m.roof, V(-b, 3.22, d / 2 - 0.06), V(b, 3.22, d / 2 - 0.06), V(-a, 2.77, porchFront + 0.24), V(a + 0.15, 2.77, porchFront + 0.24));
  beam(fixed, m.faded, V(-a, 2.69, porchFront + 0.22), V(a + 0.15, 2.69, porchFront + 0.22), 0.13);
  for (const side of [-1, 1]) beam(fixed, m.faded, V(side * a, 2.69, porchFront + 0.22), V(side * b, 3.16, d / 2 - 0.01), 0.12);
  const positions = [-4.45, -2.85, -1.18, 1.2, 3.02, 4.56];
  for (const px of positions) {
    box(fixed, m.trim, 0.147, 2.19, 0.147, px, 1.59, porchFront - 0.14);
    box(fixed, m.faded, 0.23, 0.16, 0.23, px, 0.58, porchFront - 0.14);
    box(fixed, m.faded, 0.22, 0.09, 0.22, px, 2.58, porchFront - 0.14);
  }
  for (let k = 1; k < positions.length; k++) {
    if (k === 3) continue;
    const from = positions[k - 1];
    const to = positions[k];
    for (const ht of [0.65, 1.16]) beam(fixed, m.faded, V(from, ht, porchFront - 0.14), V(to, ht, porchFront - 0.14), 0.071, 0.087);
    for (let i = 1; i < 9; i++) box(fixed, m.trim, 0.036, 0.48, 0.044, T.MathUtils.lerp(from, to, i / 9), 0.90, porchFront - 0.14);
  }
  for (let i = 0; i < 3; i++) box(fixed, m.timber, 1.83 + i * 0.12, 0.151, 0.48 + i * 0.34, 0.04, 0.417 - i * 0.153, porchFront + 0.09);
  box(fixed, m.shutters, 1.18, 2.10, 0.12, 0.02, 1.55, d / 2 + 0.043);
  for (const side of [-1, 1]) box(fixed, m.trim, 0.10, 2.14, 0.17, 0.02 + side * 0.65, 1.56, d / 2 + 0.082);
  box(fixed, m.trim, 1.40, 0.12, 0.17, 0.02, 2.63, d / 2 + 0.08);
  box(fixed, light, 0.74, 0.71, 0.031, 0.02, 1.97, d / 2 + 0.12);
  box(fixed, m.trim, 0.033, 0.71, 0.044, 0.02, 1.97, d / 2 + 0.15);
  cylinder(fixed, m.yellow, 0.044, 0.048, 0.055, 0.44, 1.46, d / 2 + 0.16, 8).rotation.x = Math.PI / 2;
  for (const side of [-1, 1]) {
    windowAt(fixed, m, side * 2.33, 1.60, d / 2 + 0.045, 0.93, 1.20, { shutters: true, light });
    windowAt(fixed, m, side * 1.98, 4.04, d / 2 + 0.045, 0.92, 1.11, { shutters: true, light });
    windowAt(fixed, m, side * 2.24, 4.0, -d / 2 - 0.035, 0.81, 1.02, { light, side: Math.PI });
    windowAt(fixed, m, side * 2.07, 1.62, -d / 2 - 0.035, 0.83, 1.19, { light, side: Math.PI });
    lantern(fixed, m, side * 0.86, 2.09, d / 2 + 0.25, porchLamp);
  }
  windowAt(fixed, m, 0, 5.72, d / 2 + 0.045, 0.70, 0.95, { light });
  box(fixed, m.faded, 2.23, 0.096, 0.102, 0, 6.37, d / 2 + 0.046);

  // A small side wing and its lower roof give the house an irregular silhouette.
  box(fixed, m.cream, 2.09, 2.34, 3.93, 4.80, 1.45, -0.62);
  roofPanel(fixed, m.roof, [3.85, 3.49], [6.05, 2.63], 4.39, -0.62, 0.17);
  beam(fixed, m.trim, V(3.85, 3.41, 1.60), V(6.05, 2.55, 1.60), 0.145);
  windowAt(fixed, m, 4.87, 1.57, 1.38, 0.81, 1.03, { light });
  for (const xx of [-3.77, 3.73]) {
    box(fixed, m.timber, 1.43, 0.21, 0.37, xx, 0.27, 5.25);
    box(fixed, m.dark, 1.34, 0.03, 0.28, xx, 0.393, 5.25);
  }
  batch(fixed);
  return { root, light, porchLamp };
}

export function makeBarn(scene: T.Scene, m: Mats) {
  const { x, z } = FARM.barn;
  const root = group(scene, x, 0, z);
  root.rotation.y = 0.245;
  const fixed = group(root);
  const d = 8.05;
  const f = d / 2;
  const back = -d / 2;
  const profile = [[-5.17, 0.12], [5.17, 0.12], [5.17, 4.25], [3.48, 6.57], [0, 8.19], [-3.48, 6.57], [-5.17, 4.25]] as const;
  facade(fixed, m.barn, profile, f, [[-1.94, 0.18], [-1.94, 3.40], [1.94, 3.40], [1.94, 0.18]]);
  facade(fixed, m.barn, profile, back);
  for (const side of [-1, 1]) {
    box(fixed, m.barn, 0.19, 4.15, d, side * 5.11, 2.16, 0);
    box(fixed, m.stone, 0.28, 0.24, d + 0.17, side * 5.06, 0.13, 0);
    box(fixed, m.stone, 3.23, 0.24, 0.24, side * 3.56, 0.13, f + 0.016);
    for (const face of [back, f]) box(fixed, m.trim, 0.174, 4.16, 0.21, side * 5.115, 2.23, face + 0.018);
    for (const zz of [-2.14, 0.04, 2.31]) windowAt(fixed, m, side * 5.23, 2.24, zz, 0.76, 0.82, { side: side * Math.PI / 2 });
    windowAt(fixed, m, side * 3.54, 1.93, f + 0.07, 0.70, 1.00);
  }
  const roof = [[-5.48, 4.21], [-3.56, 6.78], [0, 8.41], [3.56, 6.78], [5.48, 4.21]] as const;
  for (let i = 0; i < roof.length - 1; i++) roofPanel(fixed, m.roof, roof[i], roof[i + 1], d + 0.78, 0, 0.18);
  fascia(fixed, m, roof, f + 0.39, back - 0.39, 0.145);
  for (const [xx, yy] of roof.slice(1, 4)) beam(fixed, m.metal, V(xx, yy + 0.035, back - 0.40), V(xx, yy + 0.035, f + 0.40), 0.079);
  for (const side of [-1, 1]) {
    box(fixed, m.trim, 0.16, 3.42, 0.18, side * 2.04, 1.80, f + 0.095);
    box(fixed, m.faded, 0.115, 3.15, 0.18, side * 1.90, 1.77, f - 0.055);
    lantern(fixed, m, side * 2.45, 2.69, f + 0.248);
  }
  box(fixed, m.trim, 4.30, 0.178, 0.205, 0, 3.51, f + 0.092);
  box(fixed, m.dark, 10.1, 0.17, 7.89, 0, 0.08, 0);
  box(fixed, m.dark, 9.15, 3.25, 0.13, 0, 1.72, -2.95);
  box(fixed, m.timber, 3.80, 0.13, 5.41, 0, 0.215, 1.30);
  for (const xx of [-1.71, 1.71]) beam(fixed, m.timber, V(xx, 0.20, 0.15), V(xx, 4.1, 0.15), 0.178);
  box(fixed, m.timber, 9.80, 0.20, 5.78, 0, 3.69, -0.58);
  lantern(fixed, m, 0.69, 2.94, 1.59);
  for (let i = 0; i < 6; i++) {
    box(fixed, m.yellow, 0.85, 0.46, 0.57, (i % 2) * 0.82 - 1.21, 0.47 + Math.floor(i / 2) * 0.42, 0.67);
  }
  windowAt(fixed, m, 0, 5.16, f + 0.058, 2.05, 1.33);
  for (const side of [-1, 1]) {
    const cx = side * 0.54;
    for (const t of [-1, 1]) beam(fixed, m.trim, V(cx - 0.46, 5.17 - t * 0.55, f + 0.185), V(cx + 0.46, 5.17 + t * 0.55, f + 0.185), 0.053);
  }
  windowAt(fixed, m, 0, 6.96, f + 0.049, 0.51, 0.58);
  box(fixed, m.barn, 1.10, 0.76, 1.02, -0.19, 8.48, -0.79);
  for (const side of [-1, 1]) {
    box(fixed, m.dark, 0.18, 0.48, 0.61, -0.19 + side * 0.52, 8.58, -0.79);
    box(fixed, m.dark, 0.65, 0.48, 0.10, -0.19, 8.58, -0.79 + side * 0.50);
    for (let i = 0; i < 4; i++) box(fixed, m.faded, 0.70, 0.034, 0.10, -0.19, 8.39 + i * 0.112, -0.79 + side * 0.55);
  }
  roofPanel(fixed, m.roof, [-0.88, 8.93], [-0.19, 9.38], 1.36, -0.79);
  roofPanel(fixed, m.roof, [-0.19, 9.38], [0.50, 8.93], 1.36, -0.79);
  pole(fixed, m.metal, V(-0.20, 9.30, -0.79), V(-0.20, 9.69, -0.79), 0.026);
  beam(fixed, m.metal, V(-0.20, 9.63, -1.14), V(-0.20, 9.63, -0.42), 0.026);

  box(fixed, m.barn, 2.71, 2.77, 5.05, 6.41, 1.49, -0.43);
  roofPanel(fixed, m.shedRoof, [5.00, 3.65], [8.01, 2.86], 5.50, -0.43, 0.16);
  beam(fixed, m.trim, V(5.00, 3.57, 2.32), V(8.01, 2.78, 2.32), 0.101);
  windowAt(fixed, m, 6.68, 1.67, 2.13, 0.74, 0.88);
  batch(fixed);

  function door(side: number) {
    const hinge = group(root, side * 1.943, 0.205, f + 0.166);
    const w = 1.91;
    const h = 3.18;
    const center = -side * w / 2;
    box(hinge, m.barn, w, h, 0.146, center, h / 2, 0);
    for (const edge of [-1, 1]) {
      box(hinge, m.trim, 0.115, h, 0.166, center + edge * (w * 0.5 - 0.055), h / 2, 0.054);
      box(hinge, m.trim, w, 0.115, 0.168, center, h / 2 + edge * (h / 2 - 0.058), 0.058);
      beam(hinge, m.trim, V(center - 0.83, h / 2 + edge * 1.46, 0.135), V(center + 0.83, h / 2 - edge * 1.46, 0.135), 0.102, 0.063);
      box(hinge, m.metal, 0.28, 0.07, 0.056, -side * 0.18, h / 2 + edge * 1.15, 0.174);
    }
    box(hinge, m.metal, 0.09, 0.166, 0.065, -side * (w - 0.18), 1.59, 0.166);
    batch(hinge);
    hinge.rotation.y = side * 0.16;
    return hinge;
  }
  return { root, left: door(-1), right: door(1) };
}

export function makeWindmill(scene: T.Scene, m: Mats) {
  const { x, z } = FARM.windmill;
  const root = group(scene, x, 0, z);
  root.rotation.y = -0.08;
  const base = group(root);
  const levels = [0.15, 2.45, 4.75, 6.82, 8.95, 9.87];
  const offset = (y: number) => T.MathUtils.lerp(1.38, 0.27, y / 9.9);
  const corners = (y: number) => [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([xx, zz]) => V(xx * offset(y), y, zz * offset(y)));
  const start = corners(levels[0]);
  const end = corners(levels[levels.length - 1]);
  for (let i = 0; i < 4; i++) {
    beam(base, m.timber, start[i], end[i], 0.162);
    box(base, m.stone, 0.44, 0.23, 0.43, start[i].x, 0.115, start[i].z);
  }
  for (let k = 0; k < levels.length - 1; k++) {
    const lower = corners(levels[k]);
    const upper = corners(levels[k + 1]);
    for (let side = 0; side < 4; side++) {
      const next = (side + 1) % 4;
      beam(base, m.metal, lower[side], lower[next], 0.083);
      beam(base, m.metal, lower[side], upper[next], 0.069);
      beam(base, m.timber, lower[next], upper[side], 0.065);
    }
  }
  cylinder(base, m.timber, 0.78, 0.78, 0.10, 0, 7.01, 0, 8);
  for (const sx of [-1, 1]) {
    beam(base, m.metal, V(sx * 0.16, 0.24, 1.23), V(sx * 0.16, 8.90, 0.40), 0.038);
  }
  for (let i = 0; i < 27; i++) box(base, m.metal, 0.37, 0.035, 0.036, 0, 0.34 + i * 0.315, 1.24 - i * 0.03);
  cylinder(base, m.metal, 0.21, 0.23, 0.75, 0, 10.05, 0, 12);
  batch(base);

  const head = group(root, 0, 10.41, 0);
  const tail = group(head);
  pole(tail, m.metal, V(0, 0, 0.67), V(1.61, 0.04, -1.72), 0.058);
  pole(tail, m.metal, V(0.04, -0.12, 0.63), V(1.90, -0.32, -1.98), 0.036);
  const vane = facade(tail, m.paleMetal, [[1.10, -0.08], [2.79, -0.48], [2.91, 0.53], [1.12, 0.17]], -0.63);
  vane.rotation.y = 0.58;
  cylinder(tail, m.metal, 0.18, 0.18, 0.62, 0, 0, 0.27, 12).rotation.x = Math.PI / 2;
  batch(tail);
  const rotor = group(head, 0, 0, 0.75);
  for (let i = 0; i < 18; i++) {
    const blade = group(rotor);
    blade.rotation.z = i * Math.PI * 2 / 18;
    const lower = V(-0.115, 0.68, -0.022);
    const upper = V(-0.27, 2.09, 0.046);
    const out = V(0.245, 2.06, 0.13);
    const inner = V(0.095, 0.70, 0.086);
    topQuad(blade, i % 5 === 2 ? m.metal : m.paleMetal, lower, inner, upper, out);
    pole(blade, m.metal, V(0, 0.18, -0.01), V(-0.015, 1.83, 0.074), 0.022, 0.019, 5);
    pole(blade, m.paleMetal, upper, out, 0.021, 0.021, 5);
  }
  const ring = new T.TorusGeometry(1.46, 0.025, 5, 72);
  mesh(rotor, ring, m.metal, 0, 0, -0.018);
  const hub = cylinder(rotor, m.metal, 0.275, 0.224, 0.23, 0, 0, 0.09, 16);
  hub.rotation.x = Math.PI / 2;
  cylinder(rotor, m.bark, 0.11, 0.11, 0.038, 0, 0, 0.23, 12).rotation.x = Math.PI / 2;
  batch(rotor);
  return { root, head, rotor };
}

export function makeSilo(scene: T.Scene, m: Mats) {
  const { x, z } = FARM.silo;
  const root = group(scene, x, 0, z);
  const r = 1.48;
  const linings = 7.55;
  cylinder(root, m.stone, 1.53, 1.66, 0.27, 0, 0.14, 0, 32);
  cylinder(root, m.silo, r, r, linings, 0, linings / 2 + 0.22, 0, 52);
  for (let j = 0; j < 13; j++) {
    const y = 0.31 + j * 0.59;
    const band = new T.TorusGeometry(r + 0.012, j % 3 ? 0.026 : 0.044, 5, 52).rotateX(Math.PI / 2);
    mesh(root, band, j % 3 ? m.metal : m.paleMetal, 0, y, 0);
  }
  const domeY = linings + 0.22;
  const roof = new T.SphereGeometry(r + 0.07, 44, 12, 0, Math.PI * 2, 0, Math.PI * 0.5).scale(1, 0.77, 1);
  mesh(root, roof, m.paleMetal, 0, domeY, 0);
  for (let i = 0; i < 16; i++) {
    const angle = i * Math.PI * 2 / 16;
    for (let k = 0; k < 8; k++) {
      const p = (j: number) => V(Math.cos(angle) * (r + 0.086) * Math.cos(j), domeY + (r + 0.09) * 0.77 * Math.sin(j), Math.sin(angle) * (r + 0.086) * Math.cos(j));
      pole(root, m.metal, p(k * 0.192), p((k + 1) * 0.192), 0.014, 0.014, 4);
    }
  }
  cylinder(root, m.metal, 0.23, 0.25, 0.11, 0, domeY + 1.18, 0, 16);
  for (const xx of [-0.19, 0.19]) beam(root, m.metal, V(xx + 0.71, 0.34, 1.38), V(xx + 0.71, 7.93, 1.38), 0.054);
  for (let i = 0; i < 28; i++) box(root, m.paleMetal, 0.37, 0.034, 0.041, 0.71, 0.46 + i * 0.27, 1.39);
  box(root, m.metal, 0.63, 0.95, 0.11, -0.30, 0.85, 1.45);
  box(root, m.paleMetal, 0.49, 0.78, 0.09, -0.30, 0.85, 1.52);
  batch(root);
  return root;
}

export function makeShed(scene: T.Scene, m: Mats) {
  const { x, z } = FARM.shed;
  const root = group(scene, x, 0, z);
  const light = m.lamp.clone();
  light.emissiveIntensity = 0.05;
  const rafters = [[-3.39, 2.86], [0, 4.32], [3.39, 2.86]] as const;
  roofPanel(root, m.shedRoof, rafters[0], rafters[1], 4.84, 0, 0.20);
  roofPanel(root, m.shedRoof, rafters[1], rafters[2], 4.84, 0, 0.20);
  for (const end of [-1, 1]) for (let j = 0; j < 2; j++) {
    beam(root, m.timber, V(rafters[j][0], rafters[j][1] - 0.13, end * 2.43), V(rafters[j + 1][0], rafters[j + 1][1] - 0.13, end * 2.43), 0.18);
  }
  for (const xx of [-3.03, 3.03]) for (const zz of [-2.14, 2.11]) {
    box(root, m.timber, 0.22, 2.77, 0.22, xx, 1.43, zz);
    box(root, m.stone, 0.33, 0.23, 0.32, xx, 0.117, zz);
    beam(root, m.timber, V(xx, 2.11, zz), V(xx * 0.78, 2.83, zz), 0.14);
  }
  box(root, m.timber, 6.23, 0.25, 0.195, 0, 2.90, 2.11);
  box(root, m.barn, 6.21, 2.61, 0.15, 0, 1.40, -2.16);
  box(root, m.timber, 6.31, 0.08, 4.46, 0, 0.062, 0);
  for (let i = 0; i < 5; i++) {
    const xx = -2.11 + (i % 3) * 0.9;
    const yy = i < 3 ? 0.4 : 1.03;
    box(root, m.timber, 0.80, 0.61, 0.68, xx, yy, -1.46);
    for (const a of [-1, 1]) box(root, m.faded, 0.085, 0.62, 0.055, xx + 0.32 * a, yy, -1.105);
  }
  lantern(root, m, -2.73, 2.35, 2.18, light);
  batch(root);
  return { root, light };
}

export function makeBarnyardDetails(scene: T.Scene, m: Mats) {
  const root = group(scene);
  const rng = random(32);
  const crates = [[2.5, -6.86], [3.42, -6.92], [12.09, -6.94], [12.74, -7.13], [-7.8, -9.6], [22.6, -7.7]];
  for (const [x, z] of crates) {
    const crate = group(root, x, 0, z);
    crate.rotation.y = (rng() - 0.5) * 0.55;
    const w = 0.57 + rng() * 0.20;
    const h = 0.47 + rng() * 0.17;
    box(crate, m.timber, w, h, w, 0, h / 2, 0);
    for (const side of [-1, 1]) {
      box(crate, m.faded, 0.053, h + 0.023, w + 0.042, side * w * 0.449, h / 2, 0);
      box(crate, m.faded, w + 0.025, 0.043, 0.054, 0, h - 0.026, side * (w * 0.5 + 0.009));
      beam(crate, m.faded, V(-w * 0.4, 0.05, side * (w * 0.5 + 0.009)), V(w * 0.4, h - 0.048, side * (w * 0.5 + 0.009)), 0.047);
    }
  }
  for (const [x, z] of [[-16.3, -6.39], [-9.41, -7.38], [12.9, -9.76], [20.67, -8.52], [24.03, -7.72]]) {
    cylinder(root, m.timber, 0.27, 0.24, 0.70, x, 0.35, z, 12);
    for (const y of [0.13, 0.53]) cylinder(root, m.metal, 0.281, 0.272, 0.06, x, y, z, 12);
  }
  const pottery = standard(0xab613e);
  for (const [x, z] of [[-17.02, -6.43], [-8.53, -6.57], [-11.1, -6.53], [2.19, -6.74]]) {
    cylinder(root, pottery, 0.195, 0.135, 0.27, x, 0.13, z, 12);
    cylinder(root, m.dark, 0.166, 0.168, 0.016, x, 0.27, z, 11);
  }
  batch(root);
}