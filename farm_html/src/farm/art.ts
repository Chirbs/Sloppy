import * as T from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { CROP_COLUMNS, CROP_ROWS, CROP_TOTAL, cropAt, FIELD_BACK, FIELD_FRONT, FIELD_RIGHT, fieldLeft, random } from './data';
import { batch, cylinder, group, mesh, pole, standard, V } from './mesh';

function canvas(w: number, h: number) {
  const surface = document.createElement('canvas');
  surface.width = w;
  surface.height = h;
  return surface.getContext('2d', { willReadFrequently: true })!;
}

function texture(ctx: CanvasRenderingContext2D, repeat = false) {
  const map = new T.CanvasTexture(ctx.canvas);
  map.colorSpace = T.SRGBColorSpace;
  map.anisotropy = 8;
  if (repeat) map.wrapS = map.wrapT = T.RepeatWrapping;
  return map;
}

function noise(ctx: CanvasRenderingContext2D, rng: () => number, intensity: number) {
  const pixels = ctx.getImageData(0, 0, ctx.canvas.width, ctx.canvas.height);
  for (let i = 0; i < pixels.data.length; i += 4) {
    const d = intensity * (rng() - 0.5);
    for (let c = 0; c < 3; c++) pixels.data[i + c] += d;
  }
  ctx.putImageData(pixels, 0, 0);
}

function boardMap(rgb: [number, number, number], count: number, horizontal: boolean, seed: number) {
  const ctx = canvas(512, 512);
  const rng = random(seed);
  if (horizontal) {
    ctx.translate(0, 512);
    ctx.rotate(-Math.PI / 2);
  }
  const w = 512 / count;
  const color = (variation: number) => `rgb(${rgb.map((c) => Math.round(c + variation)).join(',')})`;
  for (let i = 0; i < count; i++) {
    const x = i * w;
    const tint = (rng() - 0.5) * 32;
    const gradient = ctx.createLinearGradient(x, 0, x + w, 0);
    gradient.addColorStop(0, color(tint - 14));
    gradient.addColorStop(0.07, color(tint + 17));
    gradient.addColorStop(0.25, color(tint + 3));
    gradient.addColorStop(0.88, color(tint - 2));
    gradient.addColorStop(1, color(tint - 25));
    ctx.fillStyle = gradient;
    ctx.fillRect(x, 0, w + 0.5, 512);
    for (let j = 0; j < 52; j++) {
      const l = x + rng() * w;
      const y = rng() * 512;
      ctx.fillStyle = rng() < 0.5 ? `rgba(29,17,9,${rng() * 0.22})` : `rgba(255,223,179,${rng() * 0.20})`;
      ctx.fillRect(l, y, 0.25 + rng() * 0.7, 10 + rng() * 90);
    }
    const ky = 65 + rng() * 380;
    const kx = x + w * (0.24 + rng() * 0.48);
    ctx.strokeStyle = 'rgba(36,21,10,.21)';
    for (let n = 0; n < 3; n++) {
      ctx.beginPath();
      ctx.ellipse(kx, ky, 0.8 + n * 1.1, 3 + n * 2.8, 0.07, 0, Math.PI * 2);
      ctx.stroke();
    }
  }
  noise(ctx, rng, 17);
  return texture(ctx, true);
}

function roofMap(seed: number) {
  const ctx = canvas(512, 512);
  const rng = random(seed);
  const rows = 24;
  const shingleH = 512 / rows;
  const shingleW = 32;
  ctx.fillStyle = '#302e2a';
  ctx.fillRect(0, 0, 512, 512);
  for (let i = 0; i < rows; i++) {
    const y = i * shingleH;
    for (let j = -1; j < 17; j++) {
      const x = (j + (i % 2) * 0.5) * shingleW;
      const v = Math.round(60 + rng() * 29);
      const fade = ctx.createLinearGradient(x, y, x, y + shingleH);
      fade.addColorStop(0, `rgb(${v - 13},${v - 11},${v - 8})`);
      fade.addColorStop(0.16, `rgb(${v},${v + 2},${v + 6})`);
      fade.addColorStop(1, `rgb(${v + 4},${v + 5},${v + 7})`);
      ctx.fillStyle = fade;
      ctx.fillRect(x, y, shingleW - 1.2, shingleH - 1.15);
      ctx.fillStyle = 'rgba(193,178,150,.18)';
      ctx.fillRect(x + 1, y + shingleH - 2, shingleW - 2, 0.8);
    }
  }
  noise(ctx, rng, 32);
  const map = texture(ctx, true);
  map.center.set(0.5, 0.5);
  map.rotation = Math.PI / 2;
  return map;
}

function windowMap() {
  const ctx = canvas(128, 192);
  const light = ctx.createRadialGradient(90, 137, 6, 63, 103, 126);
  light.addColorStop(0, '#e2b67d');
  light.addColorStop(0.42, '#a98a69');
  light.addColorStop(0.78, '#525254');
  light.addColorStop(1, '#343537');
  ctx.fillStyle = light;
  ctx.fillRect(0, 0, 128, 192);
  const reflection = ctx.createLinearGradient(0, 5, 38, 147);
  reflection.addColorStop(0, 'rgba(191,215,224,.37)');
  reflection.addColorStop(1, 'rgba(188,203,207,0)');
  ctx.fillStyle = reflection;
  ctx.beginPath();
  ctx.moveTo(0, 0);
  ctx.lineTo(89, 0);
  ctx.lineTo(13, 156);
  ctx.lineTo(0, 172);
  ctx.closePath();
  ctx.fill();
  noise(ctx, random(578), 7);
  return texture(ctx);
}

export function makeMaterials() {
  const redMap = boardMap([139, 53, 35], 43, false, 9);
  const creamMap = boardMap([194, 169, 119], 27, true, 10);
  const logMap = boardMap([107, 75, 43], 11, false, 83);
  const steelMap = boardMap([128, 129, 116], 56, false, 5);
  const shakes = roofMap(70);
  const panes = windowMap();
  return {
    barn: standard(0xffffff, { map: redMap, bumpMap: redMap, bumpScale: 0.045, side: T.DoubleSide }),
    cream: standard(0xffffff, { map: creamMap, bumpMap: creamMap, bumpScale: 0.026, side: T.DoubleSide }),
    roof: standard(0xf2efeb, { map: shakes, bumpMap: shakes, bumpScale: 0.075, side: T.DoubleSide }),
    shedRoof: standard(0xbb9a70, { map: shakes, bumpMap: shakes, bumpScale: 0.04, side: T.DoubleSide }),
    timber: standard(0xe1c69a, { map: logMap, bumpMap: logMap, bumpScale: 0.028 }),
    bark: standard(0xa79475, { map: logMap, bumpMap: logMap, bumpScale: 0.085 }),
    trim: standard(0xe7d8b7),
    faded: standard(0xc3b18c),
    shutters: standard(0x47524a),
    stone: standard(0x827861),
    darkStone: standard(0x5a5143),
    brick: standard(0x885844),
    dark: standard(0x322819),
    metal: standard(0x6e6c62, { roughness: 0.57, metalness: 0.28 }),
    silo: standard(0xd3d2c9, { map: steelMap, bumpMap: steelMap, bumpScale: 0.011, metalness: 0.28, roughness: 0.56 }),
    paleMetal: standard(0xbdb7a1, { metalness: 0.18, roughness: 0.56, side: T.DoubleSide }),
    green: standard(0x476438, { roughness: 0.49 }),
    greenDark: standard(0x293e2a),
    tire: standard(0x282521),
    tread: standard(0x38342a),
    yellow: standard(0xd8a640, { roughness: 0.54 }),
    glass: standard(0x2f3936, { roughness: 0.35, metalness: 0.27 }),
    warmGlass: standard(0xb49067, { map: panes, emissiveMap: panes, emissive: 0xffa95e, emissiveIntensity: 0.73, roughness: 0.42 }),
    lamp: standard(0xffc16e, { emissive: 0xff9a35, emissiveIntensity: 1.75 }),
  };
}

export type Mats = ReturnType<typeof makeMaterials>;

export async function loadArt() {
  const loader = new T.TextureLoader();
  const [valley, canopy, wheat] = await Promise.all([
    loader.loadAsync('/images/valley.jpg'),
    loader.loadAsync('/images/oak-canopy.webp'),
    loader.loadAsync('/images/wheat.png'),
  ]);
  for (const map of [valley, canopy, wheat]) {
    map.colorSpace = T.SRGBColorSpace;
    map.anisotropy = map === valley ? 8 : 3;
  }
  valley.wrapS = T.MirroredRepeatWrapping;
  return { valley, canopy, wheat };
}

export function makeSky(parent: T.Scene, valley: T.Texture) {
  const material = new T.ShaderMaterial({
    side: T.BackSide,
    depthWrite: false,
    fog: false,
    uniforms: { valley: { value: valley } },
    vertexShader: `varying vec3 vDirection;
      void main() { vDirection = position; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }`,
    fragmentShader: `varying vec3 vDirection;
      uniform sampler2D valley;
      void main() {
        vec3 p = normalize(vDirection);
        float h = asin(p.y);
        float yaw = atan(p.x, -p.z);
        float u = 0.52 + yaw / 1.79 + sign(yaw) * 0.24492 * smoothstep(1.05, 3.14159265, abs(yaw));
        float v = 0.085 + h / 0.455;
        vec3 farValley = texture2D(valley, vec2(u, clamp(v, 0.0, 0.999))).rgb;
        vec3 zenith = vec3(0.041, 0.160, 0.291);
        vec3 nadir = vec3(0.115, 0.119, 0.063);
        farValley = mix(farValley, zenith, smoothstep(0.86, 1.40, v));
        farValley = mix(farValley, nadir, 1.0 - smoothstep(-0.20, 0.02, v));
        float glow = pow(max(0.0, dot(p, normalize(vec3(-0.70, 0.18, -0.69)))), 35.0);
        farValley += glow * vec3(0.25, 0.116, 0.03);
        gl_FragColor = vec4(farValley, 1.0);
        #include <colorspace_fragment>
      }`,
  });
  const sky = mesh(parent, new T.SphereGeometry(222, 48, 32), material);
  sky.renderOrder = -100;
  sky.frustumCulled = false;
  return sky;
}

export function terrainY(x: number, z: number) {
  const radius = Math.max(Math.abs(x) - 24, -z - 21, z - 37, 0);
  const weight = Math.min(1, radius / 19);
  return weight * (2.0 + 1.55 * Math.sin(x * 0.075 + z * 0.07) + 1.55 * Math.cos(z * 0.115 - x * 0.055));
}

function groundMap(soil: boolean) {
  const ctx = canvas(256, 256);
  const rng = random(soil ? 115 : 719);
  const image = ctx.createImageData(256, 256);
  const rgb = soil ? [147, 110, 66] : [111, 115, 64];
  for (let y = 0; y < 256; y++) for (let x = 0; x < 256; x++) {
    const i = (y * 256 + x) * 4;
    const organic = Math.sin(x * 0.11 + Math.cos(y * 0.08)) * 6 + Math.sin(y * 0.21 + x * 0.08) * 5;
    const value = organic + (rng() - 0.5) * 45;
    for (let c = 0; c < 3; c++) image.data[i + c] = rgb[c] + value;
    image.data[i + 3] = 255;
  }
  ctx.putImageData(image, 0, 0);
  for (let i = 0; i < 1100; i++) {
    ctx.fillStyle = i % 2 ? 'rgba(32,24,15,.27)' : 'rgba(227,204,156,.25)';
    const x = rng() * 256;
    const y = rng() * 256;
    ctx.fillRect(x, y, rng() * (soil ? 4 : 1.4) + 1, rng() * 2 + 1);
  }
  return texture(ctx, true);
}

export function makeGround(parent: T.Scene) {
  const grassMap = groundMap(false);
  const grass = standard(0xffffff, { map: grassMap, vertexColors: true });
  const geo = new T.PlaneGeometry(322, 322, 142, 142).rotateX(-Math.PI / 2);
  const pos = geo.getAttribute('position');
  const uv = geo.getAttribute('uv');
  const colors: number[] = [];
  for (let i = 0; i < pos.count; i++) {
    const x = pos.getX(i);
    const z = pos.getZ(i);
    pos.setY(i, terrainY(x, z) - 0.028);
    uv.setXY(i, x * 0.22, z * 0.22);
    const patch = 0.84 + Math.cos(x * 0.134 + Math.cos(z * 0.173)) * Math.sin(z * 0.21 + x * 0.07) * 0.19;
    const yard = Math.exp(-(Math.pow((x - 12.8) / 7, 2) + Math.pow((z + 6) / 4.5, 2))) * 0.23;
    colors.push(patch + yard, patch - yard * 0.50, patch - yard * 0.60);
  }
  geo.setAttribute('color', new T.Float32BufferAttribute(colors, 3));
  geo.computeVertexNormals();
  mesh(parent, geo, grass).receiveShadow = true;

  const soilMap = groundMap(true);
  const soil = standard(0xa07a4c, { map: soilMap, vertexColors: true });
  const field = new T.PlaneGeometry(1, 1, 92, 60).rotateX(-Math.PI / 2);
  const fp = field.getAttribute('position');
  const fu = field.getAttribute('uv');
  const fc: number[] = [];
  for (let i = 0; i < fp.count; i++) {
    const z = FIELD_BACK + (fp.getZ(i) + 0.5) * (FIELD_FRONT - FIELD_BACK);
    const l = fieldLeft(z);
    const x = l + (fp.getX(i) + 0.5) * (FIELD_RIGHT - l);
    const furrow = Math.cos(x * 12.8 + Math.sin(z * 1.6) * 0.17);
    fp.setXYZ(i, x, 0.018 + furrow * 0.009, z);
    fu.setXY(i, x * 0.52, z * 0.44);
    const a = 0.84 + furrow * 0.19 + Math.sin(x * 0.73 + z * 0.32) * 0.10;
    fc.push(a, a, a);
  }
  field.setAttribute('color', new T.Float32BufferAttribute(fc, 3));
  field.computeVertexNormals();
  mesh(parent, field, soil).receiveShadow = true;

  const ctx = canvas(256, 512);
  ctx.drawImage(soilMap.image as HTMLCanvasElement, 0, 0, 256, 256);
  ctx.drawImage(soilMap.image as HTMLCanvasElement, 0, 256, 256, 256);
  const rng = random(61);
  const dirt = ctx.getImageData(0, 0, 256, 512);
  for (let y = 0; y < 512; y++) for (let x = 0; x < 256; x++) {
    const i = (y * 256 + x) * 4;
    const edge = Math.min(x, 255 - x);
    const ruts = Math.exp(-Math.pow((x - 70) * 0.039, 2)) + Math.exp(-Math.pow((x - 184) * 0.043, 2));
    const middle = Math.exp(-Math.pow((x - 126) / 17, 2)) * (5 + rng() * 10);
    dirt.data[i] += ruts * 11 - middle;
    dirt.data[i + 1] += ruts * 8 + middle * 0.10;
    dirt.data[i + 2] += ruts * 7 - middle * 0.28;
    dirt.data[i + 3] = 255 * T.MathUtils.smoothstep(edge + Math.sin(y * 0.19) * 5, 3, 31);
  }
  ctx.putImageData(dirt, 0, 0);
  const track = texture(ctx);
  track.wrapT = T.RepeatWrapping;
  const road = standard(0xe1cbaa, { map: track, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -1, side: T.DoubleSide });
  const points: T.Vector3[] = [];
  for (let z = 43; z > FIELD_BACK + 0.56; z -= 1.29) points.push(V(fieldLeft(Math.min(z, FIELD_FRONT)) - 1.95 + Math.max(z - FIELD_FRONT, 0) * 0.29, 0, z));
  points.push(V(-21.15, 0, 0.46), V(-17.5, 0, -1.39), V(-11, 0, -1.94), V(-4, 0, -1.74), V(4, 0, -2.06), V(11.8, 0, -2.24), V(19.7, 0, -2.95), V(27, 0, -4.93), V(41, 0, -7.54));
  pathMesh(parent, road, points, 4.25);
  pathMesh(parent, road, [V(19, 0, -4.14), V(17, 0, -7), V(16.2, 0, -12), V(18.7, 0, -20), V(24.8, 0, -25.5), V(27.6, 0, -40)], 3.3);
  pathMesh(parent, road, [V(-14, 0, -1.65), V(-13.3, 0, -6.2), V(-12.05, 0, -8.6)], 1.55);
  return track;
}

function pathMesh(parent: T.Scene, material: T.Material, points: T.Vector3[], width: number) {
  const path = new T.CatmullRomCurve3(points);
  const stations = Math.ceil(path.getLength() * 2);
  const positions: number[] = [];
  const index: number[] = [];
  const uv: number[] = [];
  for (let s = 0; s <= stations; s++) {
    const t = s / stations;
    const at = path.getPointAt(t);
    const tan = path.getTangentAt(t);
    const half = width * (0.48 + 0.05 * Math.cos(s * 0.11));
    for (const edge of [-1, 1]) {
      const x = at.x - tan.z * half * edge;
      const z = at.z + tan.x * half * edge;
      positions.push(x, terrainY(x, z) + 0.026, z);
      uv.push(edge === -1 ? 0 : 1, s * 0.075);
    }
    const i = s * 2;
    if (s < stations) index.push(i, i + 2, i + 1, i + 1, i + 2, i + 3);
  }
  const geo = new T.BufferGeometry();
  geo.setAttribute('position', new T.Float32BufferAttribute(positions, 3));
  geo.setAttribute('uv', new T.Float32BufferAttribute(uv, 2));
  geo.setIndex(index);
  geo.computeVertexNormals();
  const road = mesh(parent, geo, material);
  road.receiveShadow = true;
}

function breeze(mat: T.Material, time: { value: number }, scale: number, wheat: boolean) {
  mat.customProgramCacheKey = () => wheat ? 'breeze-wheat' : 'breeze-grass';
  mat.onBeforeCompile = (shader) => {
    shader.uniforms.farmTime = time;
    shader.vertexShader = `uniform float farmTime;\n${shader.vertexShader}`.replace('#include <begin_vertex>', `
      #include <begin_vertex>
      vec3 root = instanceMatrix[3].xyz;
      float gust = sin(farmTime * 1.23 + root.x * .41 + root.z * .19) * .70 + sin(farmTime * 2.15 + root.z * 1.11) * .20;
      float flex = pow(max(0.0, position.y), 1.65);
      transformed.x += flex * (${scale.toFixed(3)} * gust + ${wheat ? '0.095' : '0.002'});
      transformed.z += flex * (${(scale * 0.53).toFixed(3)} * gust - 0.025);
    `);
    if (wheat) shader.fragmentShader = shader.fragmentShader.replace('#include <map_fragment>', `
      #include <map_fragment>
      diffuseColor.rgb *= mix(vec3(.29, .29, .21), vec3(1.16, 1.03, .84), smoothstep(0.0, .94, vMapUv.y));
    `);
  };
}

export function makeWheat(parent: T.Scene, map: T.Texture, time: { value: number }) {
  const rng = random(1019);
  const stems = new T.PlaneGeometry(0.299, 1.36, 1, 2).translate(0, 0.68, 0);
  const cross = stems.clone().rotateY(Math.PI * 0.49);
  const wheat = mergeGeometries([stems, cross]);
  cross.dispose();
  const mat = new T.MeshBasicMaterial({ map, alphaTest: 0.27, side: T.DoubleSide, toneMapped: false, alphaToCoverage: true });
  breeze(mat, time, 0.118, true);
  const stubble = new T.ConeGeometry(0.021, 0.23, 3).translate(0, 0.105, 0);
  const straw = standard(0xb28f4b, { roughness: 1 });
  const ripePatches: T.InstancedMesh[] = [];
  const cutPatches: T.InstancedMesh[] = [];
  const dummy = new T.Object3D();
  const color = new T.Color();
  const palette = [0xffeac4, 0xf6c981, 0xffda9c, 0xd9ad63, 0xffe7b4, 0xd0a465, 0xffeacc];
  for (let i = 0; i < CROP_TOTAL; i++) {
    const row = Math.floor(i / CROP_COLUMNS);
    const col = i % CROP_COLUMNS;
    const gather = (u: number, v: number) => {
      const z = FIELD_BACK + ((row + v) / CROP_ROWS) * (FIELD_FRONT - FIELD_BACK);
      const left = fieldLeft(z);
      return [left + ((col + u) / CROP_COLUMNS) * (FIELD_RIGHT - left), z];
    };
    const nu = Math.round(17 - row * 1.85);
    const nv = 32;
    const patch = new T.InstancedMesh(row === 0 ? stems : wheat, mat, nu * nv * 2);
    const cutPatch = new T.InstancedMesh(stubble, straw, 130);
    let slot = 0;
    for (let v = 0; v < nv; v++) for (let u = 0; u < nu; u++) for (let n = 0; n < 2; n++) {
      const [x, z] = gather((u + rng()) / nu, (v + rng()) / nv);
      const variant = palette[Math.floor(rng() * palette.length)];
      const region = 0.91 + Math.sin(z * 0.48 + x * 0.62) * 0.11 + rng() * 0.12;
      const outskirts = x - fieldLeft(z) < 0.38 || FIELD_RIGHT - x < 0.35 || z - FIELD_BACK < 0.65;
      const h = (0.56 + Math.pow(rng(), 0.63) * 0.65) * (outskirts ? 0.79 : 1) * (row === 0 ? 0.91 : 1);
      dummy.position.set(x, 0.004 - rng() * 0.02, z);
      dummy.scale.set(0.68 + rng() * 0.55, h * region, 0.70 + rng() * 0.55);
      dummy.rotation.set((rng() - 0.50) * 0.32, rng() * Math.PI * 2, (rng() - 0.52) * 0.38);
      dummy.updateMatrix();
      patch.setMatrixAt(slot, dummy.matrix);
      const shade = 0.8 + rng() * 0.41 + Math.sin(x * 0.51 + z * 0.36) * 0.087;
      patch.setColorAt(slot++, color.setHex(variant).multiplyScalar(shade));
    }
    for (let k = 0; k < cutPatch.count; k++) {
      const [x, z] = gather(rng(), rng());
      dummy.position.set(x, 0, z);
      dummy.scale.set(1, 0.5 + rng() * 0.65, 1);
      dummy.rotation.set(0, rng() * 6.28, 0.17);
      dummy.updateMatrix();
      cutPatch.setMatrixAt(k, dummy.matrix);
    }
    parent.add(patch, cutPatch);
    cutPatch.visible = false;
    ripePatches.push(patch);
    cutPatches.push(cutPatch);
  }
  return { ripePatches, cutPatches };
}

export function makeGrass(parent: T.Scene, time: { value: number }) {
  const rng = random(8721);
  const pos: number[] = [];
  const rgb: number[] = [];
  for (let b = 0; b < 5; b++) {
    const yaw = b * 2.4;
    const x = Math.cos(yaw), z = Math.sin(yaw);
    const h = 0.23 + rng() * 0.32;
    const w = 0.022 + rng() * 0.035;
    const tip = 0.11 + rng() * 0.10;
    pos.push(-w * z, 0, w * x, w * z, 0, -w * x, x * tip * 0.40, h * 0.64, z * tip * 0.40,
      -w * z, 0, w * x, x * tip * 0.40, h * 0.64, z * tip * 0.40, x * tip, h, z * tip);
    for (const light of [0.55, 0.61, 0.82, 0.57, 0.85, 1.12]) rgb.push(light, light, light * 0.91);
  }
  const geo = new T.BufferGeometry();
  geo.setAttribute('position', new T.Float32BufferAttribute(pos, 3));
  geo.setAttribute('color', new T.Float32BufferAttribute(rgb, 3));
  geo.computeVertexNormals();
  const mat = new T.MeshBasicMaterial({ vertexColors: true, side: T.DoubleSide, toneMapped: false });
  breeze(mat, time, 0.144, false);
  const grass = new T.InstancedMesh(geo, mat, 7600);
  const dummy = new T.Object3D();
  const color = new T.Color();
  const palette = [0x93934a, 0x82843f, 0xb4a75b, 0xa8a259, 0x777c3d, 0x647637, 0x85834d];
  let i = 0;
  for (let n = 0; n < 25000 && i < grass.count; n++) {
    let x: number, z: number;
    if (n < 3000) {
      z = FIELD_BACK + rng() * 32;
      x = fieldLeft(z) - rng() * 6.2;
      const dist = fieldLeft(z) - x;
      if (dist > 0.54 && dist < 3.48 && rng() > 0.027) continue;
    } else if (n < 5800) {
      x = -28 + rng() * 57;
      z = -6.7 + rng() * 8.10;
      if (z < -0.45 && z > -3.48 && rng() > 0.073) continue;
    } else {
      x = -42 + rng() * 84;
      z = -35 + rng() * 77;
      if (x > -18 && x < 27 && z > -15 && z < -3.0 && rng() > 0.15) continue;
    }
    if (cropAt(x, z) >= 0) continue;
    dummy.position.set(x, terrainY(x, z) - 0.02, z);
    const scale = 0.38 + Math.pow(rng(), 1.5) * 0.98;
    dummy.scale.setScalar(scale);
    dummy.rotation.set(0, rng() * Math.PI * 2, 0);
    dummy.updateMatrix();
    grass.setMatrixAt(i, dummy.matrix);
    grass.setColorAt(i++, color.setHex(palette[Math.floor(rng() * palette.length)]));
  }
  grass.count = i;
  parent.add(grass);
}

export function softShadow(parent: T.Object3D, shadow: T.Texture, x: number, z: number, w: number, d: number, strength: number) {
  const material = new T.MeshBasicMaterial({ color: 0x211a0f, map: shadow, opacity: strength, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -1 });
  const shape = mesh(parent, new T.PlaneGeometry(w, d), material, x, terrainY(x, z) + 0.032, z);
  shape.rotation.x = -Math.PI / 2;
  return shape;
}

export function shadowTexture() {
  const ctx = canvas(96, 96);
  const fade = ctx.createRadialGradient(48, 48, 2, 48, 48, 48);
  fade.addColorStop(0, 'rgba(255,255,255,1)');
  fade.addColorStop(0.35, 'rgba(255,255,255,.75)');
  fade.addColorStop(0.70, 'rgba(255,255,255,.24)');
  fade.addColorStop(1, 'rgba(255,255,255,0)');
  ctx.fillStyle = fade;
  ctx.fillRect(0, 0, 96, 96);
  return texture(ctx);
}

export function makeTrees(parent: T.Scene, mats: Mats, atlas: T.Texture, shadow: T.Texture) {
  const leafy = new T.MeshBasicMaterial({ map: atlas, color: 0xe4dfad, vertexColors: true, alphaTest: 0.41, alphaToCoverage: true, side: T.DoubleSide, toneMapped: false });
  const rng = random(5432);
  const trees = [
    [-17.35, 1.15, 10.8], [-23.8, -5.4, 11.6], [-21.4, -15.3, 9.2], [-16.9, -19.1, 7.2], [-8.7, -17.5, 8.4],
    [0.7, -19.3, 10.9], [4.8, -18.6, 8.1], [17.9, -17.9, 11.6], [21.7, -12.8, 8.8], [27.2, -9.4, 11.2],
    [31, -0.1, 9.7], [27.6, 12.2, 8.4], [29.1, 23.8, 8.0], [25.3, 35.7, 9.9], [-11.1, 25.1, 8.2],
    [-18.1, 14.3, 6.8], [-18.7, 8.3, 6.0], [-9.4, 32.4, 9], [1.3, 39.8, 8.9], [13.8, 42.2, 10.7], [-13.8, 10.7, 12.5],
  ];
  const orchard = group(parent, trees[0][0], 0, trees[0][1]);
  const shared = group(parent);
  const atlasPlane = new T.PlaneGeometry(1, 1);
  function tuft(parent: T.Group, x: number, y: number, z: number, size: number, lean: number, lit: number, pair = 3) {
    const spin = rng() * Math.PI;
    const variant = Math.floor(rng() * 4);
    for (let j = 0; j < pair; j++) {
      const geo = atlasPlane.clone();
      const uv = geo.getAttribute('uv');
      const colors: number[] = [];
      for (let i = 0; i < uv.count; i++) {
        uv.setXY(i, (uv.getX(i) * 0.986 + (variant % 2) + 0.007) * 0.5, (uv.getY(i) * 0.986 + (variant < 2 ? 1 : 0) + 0.007) * 0.5);
        const tint = lit * (i < 2 ? 1 : 0.72) * (0.92 + j * 0.075);
        colors.push(tint, tint * 0.993, tint * 0.83);
      }
      geo.setAttribute('color', new T.Float32BufferAttribute(colors, 3));
      const leaf = mesh(parent, geo, leafy, x, y, z);
      leaf.scale.set(size, size * (0.77 + rng() * 0.21), size);
      leaf.rotation.set((rng() - 0.5) * 0.55, spin + j * (Math.PI / pair), lean);
    }
  }
  for (let i = 0; i < trees.length; i++) {
    const [x, z, h] = trees[i];
    const tree = i === 0 ? orchard : group(shared, x, terrainY(x, z), z);
    const root = V(0, -0.11, 0);
    const bole = V(-h * 0.032, h * 0.33, h * 0.021);
    const fork = V(h * 0.025, h * 0.53, 0);
    pole(tree, mats.bark, root, bole, h * 0.053, h * 0.032, 9);
    pole(tree, mats.bark, bole, fork, h * 0.032, h * 0.024, 9);
    pole(tree, mats.bark, fork, V(-0.13, h * 0.81, 0.14), h * 0.024, h * 0.007, 8);
    for (let j = 0; j < 7; j++) {
      const angle = j * Math.PI * 2 / 7 + rng() * 0.42;
      const radius = h * (0.19 + rng() * 0.16);
      const bx = Math.cos(angle) * radius;
      const bz = Math.sin(angle) * radius;
      const by = h * (0.60 + rng() * 0.17);
      const bend = V(bx * 0.54, by - h * 0.11, bz * 0.54);
      const tip = V(bx, by, bz);
      pole(tree, mats.bark, j % 3 ? fork : bole, bend, h * 0.015, h * 0.010);
      pole(tree, mats.bark, bend, tip, h * 0.01, h * 0.003);
      tuft(tree, bx, by + h * 0.04, bz, h * (0.44 + rng() * 0.15), rng() - 0.5, 0.79 + rng() * 0.30);
      tuft(tree, bx * 0.68 - h * 0.06, by + h * 0.16, bz * 0.68, h * (0.34 + rng() * 0.12), rng() - 0.5, 0.96 + rng() * 0.18, 2);
      if (j < 5) {
        const rootTip = V(Math.cos(angle) * (h * 0.11), 0.014, Math.sin(angle) * (h * 0.11));
        pole(tree, mats.bark, V(0, h * 0.055, 0), rootTip, h * 0.021, h * 0.004, 5);
      }
    }
    tuft(tree, 0, h * 0.91, 0, h * 0.53, 0.11, 1.18);
    if (i < 14 || i === trees.length - 1) softShadow(parent, shadow, x + 0.47, z - 0.35, h * 1.53, h * 0.96, 0.58);
  }
  for (let i = 0; i < 39; i++) {
    const x = -61 + (i + rng()) * 3.13;
    const z = -29 - rng() * 9.2;
    const y = terrainY(x, z);
    const h = 3.8 + rng() * 5.0;
    cylinder(shared, mats.bark, 0.041, h * 0.035, h * 0.69, x, y + h * 0.34, z, 6);
    tuft(shared, x, y + h * 0.72, z, h * 0.91, rng() - 0.5, 0.58 + rng() * 0.24, 2);
    tuft(shared, x - h * 0.17, y + h * 0.89, z + 0.12, h * 0.47, rng() - 0.5, 0.62 + rng() * 0.24, 2);
  }
  for (let i = 0; i < 95; i++) {
    const angle = i * 2.399;
    const radius = 34 + rng() * 38;
    const x = Math.sin(angle) * radius;
    const z = Math.cos(angle) * (radius + 5);
    const y = terrainY(x, z);
    const h = 2.6 + rng() * 5.0;
    cylinder(shared, mats.bark, 0.055, h * 0.041, h * 0.72, x, y + h * 0.34, z, 6);
    tuft(shared, x, y + h * 0.72, z, h * 0.98, rng() - 0.5, 0.65 + rng() * 0.32, 2);
    if (z < -20) tuft(shared, x - 0.62, y + h * 0.95, z, h * 0.58, 0, 0.81, 2);
  }
  atlasPlane.dispose();
  batch(shared, true, true);
  batch(orchard, true, true);
  return orchard;
}