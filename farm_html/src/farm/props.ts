import * as T from 'three';
import { FARM, FIELD_BACK, fieldLeft, random } from './data';
import { terrainY, type Mats } from './art';
import { batch, beam, box, cylinder, group, mesh, pole, standard, V } from './mesh';

export function makeTractor(scene: T.Scene, m: Mats) {
  const { x, z } = FARM.tractor;
  const root = group(scene, x, 0, z);
  root.rotation.y = -0.24;
  const body = group(root);
  box(body, m.greenDark, 3.66, 0.28, 0.87, 0.06, 0.74, 0);
  box(body, m.green, 1.70, 0.64, 0.824, -0.91, 1.24, 0);
  box(body, m.green, 1.63, 0.12, 0.77, -0.90, 1.62, 0);
  box(body, m.green, 0.44, 0.65, 0.78, -1.77, 1.26, 0);
  box(body, m.dark, 0.031, 0.48, 0.652, -2.004, 1.26, 0);
  for (let i = 0; i < 7; i++) box(body, m.metal, 0.046, 0.031, 0.61, -2.019, 1.07 + i * 0.056, 0);
  box(body, m.green, 0.38, 0.21, 1.0, -1.95, 0.74, 0);
  cylinder(body, m.metal, 0.058, 0.081, 0.97, -1.34, 2.02, -0.23, 9);
  cylinder(body, m.dark, 0.074, 0.074, 0.078, -1.34, 2.54, -0.23, 8);
  for (const side of [-1, 1]) {
    box(body, m.yellow, 1.65, 0.055, 0.034, -0.81, 1.44, side * 0.426);
    box(body, m.greenDark, 1.09, 0.29, 0.067, -0.92, 1.12, side * 0.416);
    for (let i = 0; i < 6; i++) box(body, m.green, 0.068, 0.154, 0.024, -1.41 + i * 0.152, 1.17, side * 0.455);
    const light = cylinder(body, m.faded, 0.111, 0.129, 0.085, -1.96, 1.37, side * 0.48, 10);
    light.rotation.z = Math.PI / 2;
    cylinder(body, m.lamp, 0.082, 0.082, 0.023, -2.011, 1.37, side * 0.48, 10).rotation.z = Math.PI / 2;
    box(body, m.green, 1.37, 0.109, 0.46, 1.14, 1.99, side * 0.89);
    for (const end of [-1, 1]) box(body, m.green, 0.23, 0.10, 0.46, 1.14 + end * 0.70, 1.95, side * 0.89).rotation.z = -end * 0.46;
    for (let k = 0; k < 2; k++) box(body, m.metal, 0.41, 0.051, 0.26, 0.29, 0.51 + k * 0.24, side * 0.62);
    box(body, m.silo, 0.103, 0.15, 0.069, -0.11, 2.48, side * 0.79);
    beam(body, m.metal, V(-0.135, 2.39, side * 0.49), V(-0.135, 2.45, side * 0.81), 0.035);
  }
  box(body, m.glass, 1.12, 0.79, 0.91, 0.53, 2.05, 0);
  for (const xx of [-0.06, 1.13]) for (const zz of [-0.476, 0.476]) {
    beam(body, m.greenDark, V(xx, 1.58, zz), V(xx + 0.027, 2.49, zz), 0.074);
  }
  box(body, m.green, 1.36, 0.134, 1.09, 0.55, 2.51, 0);
  box(body, m.greenDark, 1.19, 0.063, 0.94, 0.55, 2.59, 0);
  cylinder(body, m.yellow, 0.082, 0.092, 0.12, 0.96, 2.663, 0.34, 10);
  box(body, m.metal, 0.28, 0.123, 0.60, 1.98, 0.69, 0);
  batch(body);

  const wheels: { group: T.Group; radius: number }[] = [];
  for (const back of [false, true]) for (const side of [-1, 1]) {
    const r = back ? 0.87 : 0.54;
    const wide = back ? 0.45 : 0.29;
    const tire = group(root, back ? 1.18 : -1.28, r, side * (back ? 0.92 : 0.68));
    cylinder(tire, m.tire, r - 0.043, r - 0.043, wide, 0, 0, 0, 24).rotation.x = Math.PI / 2;
    for (const at of [-1, 1]) {
      mesh(tire, new T.TorusGeometry(r * 0.72, r * 0.125, 7, 28), m.tire, 0, 0, at * wide * 0.36);
      cylinder(tire, m.yellow, r * 0.514, r * 0.514, wide * 0.078, 0, 0, at * wide * 0.535, 21).rotation.x = Math.PI / 2;
      mesh(tire, new T.TorusGeometry(r * 0.45, r * 0.043, 5, 21), m.yellow, 0, 0, at * wide * 0.59);
      cylinder(tire, m.greenDark, r * 0.185, r * 0.19, wide * 0.134, 0, 0, at * wide * 0.64, 10).rotation.x = Math.PI / 2;
      for (let i = 0; i < 6; i++) cylinder(tire, m.metal, 0.026, 0.026, 0.024, Math.cos(i * 1.047) * r * 0.29, Math.sin(i * 1.047) * r * 0.29, at * wide * 0.62, 6).rotation.x = Math.PI / 2;
    }
    const lugs = back ? 20 : 15;
    for (let i = 0; i < lugs; i++) {
      const lug = group(tire);
      lug.rotation.z = (i / lugs) * Math.PI * 2;
      for (const l of [-1, 1]) {
        const block = box(lug, m.tread, r * 0.162, 0.065, wide * 0.57, l * 0.071, r - 0.019, l * wide * 0.25);
        block.rotation.y = -l * 0.49;
      }
    }
    batch(tire);
    wheels.push({ group: tire, radius: r });
  }
  return { root, wheels };
}

function hayTexture() {
  const c = document.createElement('canvas');
  c.width = c.height = 256;
  const ctx = c.getContext('2d')!;
  const rng = random(911);
  ctx.fillStyle = '#ad793a';
  ctx.fillRect(0, 0, 256, 256);
  for (let i = 0; i < 5300; i++) {
    const x = rng() * 256;
    const y = rng() * 256;
    const gray = rng() * 85;
    ctx.strokeStyle = `rgb(${130 + gray},${86 + gray * 0.87},${43 + gray * 0.58})`;
    ctx.lineWidth = rng() * 1.75 + 0.18;
    ctx.beginPath();
    ctx.moveTo(x, y);
    ctx.lineTo(x + (rng() - 0.48) * 15, y + rng() * 16);
    ctx.stroke();
  }
  const map = new T.CanvasTexture(c);
  map.colorSpace = T.SRGBColorSpace;
  map.anisotropy = 8;
  return map;
}

export function makeHay(scene: T.Scene, m: Mats) {
  const { x, z } = FARM.hay;
  const root = group(scene, x, 0, z);
  const map = hayTexture();
  const hay = standard(0xffe7b7, { map, bumpMap: map, bumpScale: 0.061 });
  const band = standard(0x806633);
  const lash = standard(0xcb9b53);
  const stack = group(root);
  for (let i = 0; i < 5; i++) {
    const ix = i % 3;
    const iy = Math.floor(i / 3);
    const ox = ix * 0.89 + iy * 0.22;
    const oy = 0.25 + iy * 0.49;
    box(stack, hay, 0.88, 0.47, 0.68, ox, oy, -0.83);
    for (const side of [-1, 1]) {
      box(stack, band, 0.018, 0.468, 0.685, ox + side * 0.27, oy, -0.83);
      box(stack, band, 0.019, 0.019, 0.685, ox + side * 0.27, oy + 0.235, -0.83);
    }
  }
  for (const xx of [-0.45, 1.11, 2.12]) box(stack, m.timber, 0.16, 0.13, 0.78, xx + 0.32, 0.079, -0.86);
  batch(stack);
  const roll = group(root, 0.34, 0.68, 0.50);
  roll.rotation.y = -0.17;
  cylinder(roll, hay, 0.68, 0.68, 0.98, 0, 0, 0, 30).rotation.x = Math.PI / 2;
  for (const side of [-1, 1]) {
    mesh(roll, new T.TorusGeometry(0.661, 0.031, 6, 36), band, 0, 0, side * 0.39);
    const shape = new T.CatmullRomCurve3(Array.from({ length: 106 }, (_, i) => {
      const t = i * 0.29;
      const r = 0.057 + i * 0.00524;
      return V(r * Math.cos(t), r * Math.sin(t), side * 0.49);
    }));
    mesh(roll, new T.TubeGeometry(shape, 106, 0.016, 5), lash);
  }
  batch(roll);
  return { root, roll };
}

function fenceLine(parent: T.Group, m: Mats, stations: [number, number][], rng: () => number) {
  stations.forEach(([x, z], i) => {
    const h = 1.08 + rng() * 0.15;
    const y = terrainY(x, z);
    cylinder(parent, m.timber, 0.104, 0.119, h, x, y + h / 2, z, 5).rotation.z = (rng() - 0.5) * 0.13;
    if (!i) return;
    const [tx, tz] = stations[i - 1];
    const ty = terrainY(tx, tz);
    for (const rail of [0.43, 0.84]) {
      beam(parent, i % 5 ? m.faded : m.timber, V(x, y + rail, z - 0.015), V(tx, ty + rail + (rng() - 0.5) * 0.13, tz - 0.015), 0.112, 0.108);
    }
  });
}

export function makeFences(scene: T.Scene, m: Mats) {
  const fixed = group(scene);
  const rng = random(373);
  const lane: [number, number][] = [];
  for (let z = 31; z > FIELD_BACK + 1; z -= 2.45) lane.push([fieldLeft(z) - 4.05 - Math.sin(z * 0.36) * 0.08, z]);
  fenceLine(fixed, m, lane, rng);
  const { x, z } = FARM.gate;
  fenceLine(fixed, m, [[-20.4, -6.52], [-18.3, -6.34], [-16.39, -6.37], [x - 1.23, z]], rng);
  fenceLine(fixed, m, [[x + 1.23, z], [-10.04, -6.09], [-8.01, -6.38], [-5.86, -6.57], [-3.54, -6.89]], rng);
  fenceLine(fixed, m, [[19.3, -5.92], [21.5, -5.95], [23.65, -6.33], [25.8, -6.75], [28.2, -7.27], [30.44, -7.63], [32.7, -8.05]], rng);
  fenceLine(fixed, m, [[-24.4, -15.2], [-22.8, -17.4], [-20.8, -19.44], [-18.4, -20.3], [-16.1, -20.63], [-13.9, -20.97], [-11.6, -21.6], [-9.4, -21.8], [-7.6, -21.55]], rng);
  fenceLine(fixed, m, [[23.9, 1.2], [25.21, 3.3], [25.5, 5.52], [25.7, 8.0], [26.54, 10.33], [26.8, 12.81], [27.45, 15.12], [27.35, 17.30], [27.48, 19.54], [27.83, 21.88], [27.62, 24.1], [27.57, 26.49]], rng);
  const gate = group(scene, x - 1.15, 0.025, z);
  const wood = m.faded;
  for (const ht of [0.26, 0.56, 0.87]) beam(gate, wood, V(0.10, ht, 0), V(2.27, ht, 0), 0.099, 0.117);
  for (const side of [0.12, 2.19]) beam(gate, m.timber, V(side, 0.16, 0.01), V(side, 0.99, 0.01), 0.119);
  beam(gate, wood, V(0.14, 0.22, 0.065), V(2.21, 0.92, 0.065), 0.091, 0.064);
  box(gate, m.metal, 0.23, 0.052, 0.053, 2.16, 0.68, 0.09);
  batch(gate);
  batch(fixed);
  return gate;
}

export function makeTrough(scene: T.Scene, m: Mats) {
  const { x, z } = FARM.trough;
  const root = group(scene, x, 0, z);
  const base = group(root);
  for (const side of [-1, 1]) {
    box(base, m.timber, 2.04, 0.46, 0.11, 0, 0.36, side * 0.45);
    box(base, m.timber, 0.11, 0.46, 0.91, side * 1.0, 0.36, 0);
    box(base, m.metal, 0.063, 0.52, 0.108, side * 0.77, 0.34, -0.47);
    box(base, m.metal, 0.061, 0.52, 0.108, side * 0.77, 0.34, 0.48);
    box(base, m.faded, 2.09, 0.08, 0.14, 0, 0.619, side * 0.45);
  }
  box(base, m.dark, 2.02, 0.14, 0.93, 0, 0.139, 0);
  const water = standard(0x526751, { roughness: 0.21, metalness: 0.4, emissive: 0x97a28b, emissiveIntensity: 0.09 });
  box(base, water, 1.91, 0.036, 0.804, 0, 0.526, 0);
  batch(base);
  const ripples = [0, 1, 2].map(() => {
    const waterRing = new T.MeshBasicMaterial({ color: 0xdde9cf, transparent: true, depthWrite: false, opacity: 0 });
    const ripple = mesh(root, new T.RingGeometry(0.43, 0.46, 38).rotateX(-Math.PI / 2), waterRing, 0, 0.549, 0);
    ripple.visible = false;
    return ripple;
  });
  return { root, ripples };
}

export function makeFlowers(scene: T.Scene, m: Mats) {
  const root = group(scene);
  const rng = random(721);
  const stalk = standard(0x657232);
  const petals = [standard(0xe6ac37), standard(0xf5c250), standard(0xbc862b)];
  const daisies = [standard(0xe9d6a2), standard(0xbc96c2), standard(0xaf775d), standard(0xd6bb8d)];
  const leaves = [standard(0x788742, { side: T.DoubleSide }), standard(0x677437, { side: T.DoubleSide })];
  const sphere = new T.SphereGeometry(1, 6, 4);
  const makeLeaf = (parent: T.Group, y: number, side: number, color: T.Material) => {
    const leaf = mesh(parent, sphere.clone(), color, side * 0.12, y, 0);
    leaf.scale.set(0.16, 0.052, 0.087);
    leaf.rotation.z = side * 0.29;
  };
  const sunflower = (x: number, z: number, h: number) => {
    const at = group(root, x, terrainY(x, z), z);
    at.rotation.y = (rng() - 0.5) * 1.88;
    at.rotation.z = (rng() - 0.5) * 0.36;
    pole(at, stalk, V(0, 0, 0), V(0.025, h, -0.017), 0.019, 0.012, 6);
    for (let k = 0; k < 3; k++) makeLeaf(at, h * (0.33 + k * 0.16), k % 2 ? -1 : 1, leaves[k % 2]);
    const head = group(at, 0.025, h, -0.01);
    head.rotation.x = -0.14 - rng() * 0.45;
    const radius = 0.072 + rng() * 0.065;
    for (let p = 0; p < 13; p++) {
      const yaw = p * Math.PI * 2 / 13;
      const petal = mesh(head, sphere.clone(), petals[p % 3], Math.cos(yaw) * radius * 1.24, Math.sin(yaw) * radius * 1.24, 0);
      petal.scale.set(radius * 0.72, radius * 0.26, radius * 0.18);
      petal.rotation.z = yaw;
    }
    cylinder(head, m.dark, radius, radius, 0.068, 0, 0, 0.021, 12).rotation.x = Math.PI / 2;
  };
  for (let i = 0; i < 54; i++) {
    const z = -2.58 + rng() * 22.5;
    sunflower(fieldLeft(z) - 3.68 - rng() * 1.05, z, 0.57 + rng() * 0.85);
  }
  for (let i = 0; i < 23; i++) sunflower(18.75 + rng() * 6.3, -5.78 - rng() * 1.32, 0.55 + rng() * 0.69);
  for (let i = 0; i < 135; i++) {
    const type = i % 4;
    let z = -6.46 + rng() * 2.87;
    let x = -19.75 + rng() * 16.8;
    if (i > 48 && i < 106) {
      z = 4 + rng() * 24;
      x = fieldLeft(z) - (i % 3 ? 4.15 : 0.24) - rng() * (i % 3 ? 1.37 : 0.31);
    } else if (i >= 106) {
      z = -7.2 + rng() * 1.3;
      x = 16.23 + rng() * 12.5;
    }
    const y = terrainY(x, z);
    const h = 0.23 + rng() * 0.42;
    pole(root, stalk, V(x, y, z), V(x + 0.035, y + h, z - 0.039), 0.012, 0.006, 4);
    const flower = mesh(root, sphere.clone(), daisies[type], x + 0.039, y + h, z - 0.04);
    const r = 0.036 + rng() * 0.038;
    flower.scale.set(r * 1.29, r * (type === 1 ? 1.75 : 0.47), r);
    flower.rotation.z = rng() * 0.21;
  }
  sphere.dispose();
  batch(root, false, true);
}

export function makeBalloon(scene: T.Scene, m: Mats) {
  const { x, z } = FARM.balloon;
  const root = group(scene, x, 21.85, z);
  const cloth = [standard(0xa65542), standard(0xe4c994), standard(0x944638), standard(0xeacf9d)];
  const profile = [[0.13, -1.31], [0.22, -1.14], [0.56, -0.90], [0.93, -0.53], [1.27, -0.01], [1.36, 0.51], [1.24, 0.96], [0.92, 1.28], [0.53, 1.49], [0.15, 1.60], [0.0, 1.63]].map(([r, y]) => new T.Vector2(r, y));
  for (let i = 0; i < 16; i++) {
    const arc = Math.PI * 2 / 16;
    mesh(root, new T.LatheGeometry(profile, 4, arc * i, arc), cloth[i % cloth.length]);
    if (i % 4 === 0) {
      const a = i * arc + Math.PI / 4;
      const vx = Math.sin(a);
      const vz = Math.cos(a);
      pole(root, m.timber, V(vx * 0.44, -1.01, vz * 0.44), V(vx * 0.34, -2.14, vz * 0.34), 0.021, 0.017, 6);
    }
  }
  box(root, m.timber, 0.65, 0.50, 0.63, 0, -2.31, 0);
  box(root, m.faded, 0.69, 0.087, 0.67, 0, -2.06, 0);
  box(root, m.dark, 0.58, 0.04, 0.56, 0, -2.00, 0);
  batch(root, false, false);
  return root;
}