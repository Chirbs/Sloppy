import * as T from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import {
  CHUNK_COLUMNS, CHUNK_SIZE, CROP_COLUMNS, CROP_ROWS, CROP_TOTAL, FIELD_BACK, FIELD_BEND_LENGTH, FIELD_BEND_POWER, FIELD_EDGE_SHIFT, FIELD_FRONT, FIELD_LEFT,
  FIELD_WIDTH, fieldLeft, fieldPoint, PLANT_COLUMNS, PLANT_SPACING, plantNoise, plantPosition,
  type FieldQuality, type FieldStats,
} from './data';

type Chunk = { mesh: T.InstancedMesh; lod: number; touched: number };
const PLANTS_PER_CHUNK_SIDE = CHUNK_SIZE / PLANT_SPACING;
const FIELD_GLSL = `
  vec2 fieldUv(vec2 world) {
    float left = ${FIELD_LEFT.toFixed(2)} + ${FIELD_EDGE_SHIFT.toFixed(2)} * pow(clamp((world.y - ${FIELD_BACK.toFixed(2)}) / ${FIELD_BEND_LENGTH.toFixed(2)}, 0.0, 1.0), ${FIELD_BEND_POWER.toFixed(2)});
    return vec2((world.x - left) / ${FIELD_WIDTH.toFixed(1)}, (world.y - ${FIELD_BACK.toFixed(1)}) / ${(FIELD_FRONT - FIELD_BACK).toFixed(1)});
  }
`;

function coverTexture() {
  const canvas = document.createElement('canvas');
  canvas.width = canvas.height = 256;
  const ctx = canvas.getContext('2d')!;
  ctx.fillStyle = '#ac833f';
  ctx.fillRect(0, 0, 256, 256);
  const colors = ['#e0ba6d', '#dbb264', '#d9aa52', '#cca057', '#b88a3b', '#efca7a', '#947333'];
  for (let i = 0; i < 4800; i++) {
    const x = plantNoise(i, 193) * 256;
    const y = plantNoise(i, 398) * 256;
    ctx.strokeStyle = colors[i % colors.length];
    ctx.lineWidth = 0.6 + plantNoise(i, 203) * 1.9;
    ctx.beginPath();
    ctx.moveTo(x, y);
    ctx.lineTo(x + plantNoise(i, 154) * 3, y + 1.5 + plantNoise(i, 54) * 5.1);
    ctx.stroke();
  }
  const map = new T.CanvasTexture(canvas);
  map.colorSpace = T.SRGBColorSpace;
  map.wrapS = map.wrapT = T.RepeatWrapping;
  map.repeat.set(192, 192);
  map.anisotropy = 4;
  return map;
}

export function createWheatField(parent: T.Scene, map: T.Texture, time: { value: number }, lowPower: boolean) {
  const root = new T.Group();
  root.name = 'Streamed wheat field: 4,194,304 procedural plants';
  parent.add(root);

  const pixels = new Uint8Array(CROP_TOTAL);
  const harvestMap = new T.DataTexture(pixels, CROP_COLUMNS, CROP_ROWS, T.RedFormat, T.UnsignedByteType);
  harvestMap.needsUpdate = true;
  const stateUniform = { value: harvestMap };
  const nearFade = { value: lowPower ? 38 : 49 };
  const farFade = { value: lowPower ? 62 : 82 };
  const stems = new T.PlaneGeometry(0.34, 1.36, 1, 3).translate(0, 0.68, 0);
  const rotated = stems.clone().rotateY(Math.PI * 0.5);
  const crossed = mergeGeometries([stems, rotated]);
  rotated.dispose();
  const simple = new T.PlaneGeometry(0.34, 1.36, 1, 1).translate(0, 0.68, 0);
  const material = new T.MeshBasicMaterial({ map, alphaTest: 0.27, side: T.DoubleSide, toneMapped: false, alphaToCoverage: true });
  material.customProgramCacheKey = () => 'streamed-wheat-v2';
  material.onBeforeCompile = (shader) => {
    shader.uniforms.harvestMap = stateUniform;
    shader.uniforms.farmTime = time;
    shader.vertexShader = `uniform sampler2D harvestMap; uniform float farmTime; varying float vCut; ${FIELD_GLSL}\n${shader.vertexShader}`.replace('#include <begin_vertex>', `
      #include <begin_vertex>
      vec3 root = (modelMatrix * instanceMatrix * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
      vCut = texture2D(harvestMap, fieldUv(root.xz)).r;
      float gust = sin(farmTime * 1.23 + root.x * .41 + root.z * .19) * .70 + sin(farmTime * 2.15 + root.z * 1.11) * .20;
      float flex = pow(max(0.0, position.y), 1.65);
      transformed.x += flex * (.118 * gust + .095);
      transformed.z += flex * (.063 * gust - .025);
      transformed.y *= mix(1.0, .055, vCut);
    `);
    shader.fragmentShader = `varying float vCut;\n${shader.fragmentShader}`.replace('#include <map_fragment>', `
      #include <map_fragment>
      if (vCut > .5) discard;
      diffuseColor.rgb *= mix(vec3(.29, .29, .21), vec3(1.16, 1.03, .84), smoothstep(0.0, .94, vMapUv.y));
    `);
  };

  const cover = coverTexture();
  const canopyMaterial = new T.MeshBasicMaterial({ map: cover, color: 0xf3d492, side: T.DoubleSide, toneMapped: false });
  canopyMaterial.customProgramCacheKey = () => 'wheat-canopy-v2';
  canopyMaterial.onBeforeCompile = (shader) => {
    shader.uniforms.harvestMap = stateUniform;
    shader.uniforms.farmTime = time;
    shader.uniforms.nearFade = nearFade;
    shader.uniforms.farFade = farFade;
    shader.vertexShader = `varying vec2 vFieldUv; varying vec3 vFieldWorld;\n${shader.vertexShader}`.replace('#include <begin_vertex>', `
      #include <begin_vertex>
      vFieldUv = uv;
      vFieldWorld = (modelMatrix * vec4(position, 1.0)).xyz;
    `);
    shader.fragmentShader = `uniform sampler2D harvestMap; uniform float farmTime; uniform float nearFade; uniform float farFade;
      varying vec2 vFieldUv; varying vec3 vFieldWorld;\n${shader.fragmentShader}`.replace('#include <map_fragment>', `
      #include <map_fragment>
      if (texture2D(harvestMap, vFieldUv).r > .5) discard;
      float distanceToEye = distance(cameraPosition, vFieldWorld);
      float coverage = smoothstep(nearFade, farFade, distanceToEye);
      float dither = fract(sin(dot(floor(vFieldWorld.xz * 19.0), vec2(12.9898, 78.233))) * 43758.5453);
      if (dither > coverage) discard;
      float waves = sin(vFieldWorld.x * .14 + vFieldWorld.z * .19 + farmTime * .73) * .035;
      float broadRows = cos(vFieldUv.x * 6.2831853 * 64.0) * .055;
      float rows = cos(vFieldUv.x * 6.2831853 * 256.0) * .024;
      float patches = sin(vFieldWorld.x * .031 + sin(vFieldWorld.z * .025)) * .036;
      diffuseColor.rgb *= .93 + waves + rows + broadRows + patches;
    `);
  };

  // A low-cost canopy stands in for distant plants, but uses the same harvest bitmap.
  const geometry = new T.PlaneGeometry(1, 1, 96, 96).rotateX(-Math.PI / 2);
  const positions = geometry.getAttribute('position');
  const uv = geometry.getAttribute('uv');
  for (let i = 0; i < positions.count; i++) {
    const u = positions.getX(i) + 0.5;
    const v = positions.getZ(i) + 0.5;
    const [x, z] = fieldPoint(u, v);
    positions.setXYZ(i, x, 0.95 + Math.sin(x * 0.35 + z * 0.24) * 0.025, z);
    uv.setXY(i, u, v);
  }
  geometry.computeVertexNormals();
  geometry.computeBoundingSphere();
  const canopy = new T.Mesh(geometry, canopyMaterial);
  root.add(canopy);

  const cache = new Map<number, Chunk>();
  const color = new T.Color();
  const dummy = new T.Object3D();
  const frustum = new T.Frustum();
  const projection = new T.Matrix4();
  const sphere = new T.Sphere();
  const lastCamera = new T.Vector3(Infinity, Infinity, Infinity);
  const lastDirection = new T.Vector3();
  const direction = new T.Vector3();
  const palette = [0xffeac4, 0xf6c981, 0xffda9c, 0xd9ad63, 0xffe7b4, 0xd0a465, 0xffeacc];
  let quality: FieldQuality = 'auto';
  let firstLoad = true;
  let revision = 0;
  let lastUpdate = -10;
  let lastTravel = false;
  let harvested = new Set<number>();
  let visible: { id: number; lod: number; distance: number }[] = [];
  let stats: FieldStats = { chunks: 0, instances: 0, cached: 0, budget: 0, quality: lowPower ? 'low' : 'high' };
  const isLow = () => quality === 'low' || (quality === 'auto' && lowPower);

  function build(id: number, lod: number) {
    const chunkRow = Math.floor(id / CHUNK_COLUMNS);
    const chunkColumn = id % CHUNK_COLUMNS;
    const z0 = FIELD_BACK + chunkRow * CHUNK_SIZE;
    const x0 = fieldLeft(z0) + chunkColumn * CHUNK_SIZE;
    const stride = lod === 0 ? 1 : 2;
    const count = (PLANTS_PER_CHUNK_SIDE / stride) ** 2;
    const mesh = new T.InstancedMesh(lod === 0 ? crossed : simple, material, count);
    mesh.position.set(x0, 0, z0);
    mesh.name = `Wheat chunk ${chunkColumn},${chunkRow} LOD${lod}`;
    let slot = 0;
    for (let row = 0; row < PLANTS_PER_CHUNK_SIDE; row += stride) for (let column = 0; column < PLANTS_PER_CHUNK_SIDE; column += stride) {
      const plantRow = chunkRow * PLANTS_PER_CHUNK_SIDE + row;
      const plantColumn = chunkColumn * PLANTS_PER_CHUNK_SIDE + column;
      const index = plantRow * PLANT_COLUMNS + plantColumn;
      const [x, z] = plantPosition(plantColumn, plantRow);
      const h = .61 + plantNoise(index, 13) * .54;
      const wave = 0.96 + Math.sin(x * .53 + z * .4) * .10;
      dummy.position.set(x - x0, 0.013, z - z0);
      dummy.rotation.set((plantNoise(index, 31) - .5) * .28, plantNoise(index, 114) * Math.PI * 2, (plantNoise(index, 67) - .52) * .33);
      dummy.scale.set(lod === 0 ? .85 + plantNoise(index, 56) * .39 : 1.85, h * wave, lod === 0 ? 1 : 1.85);
      dummy.updateMatrix();
      mesh.setMatrixAt(slot, dummy.matrix);
      mesh.setColorAt(slot++, color.setHex(palette[Math.floor(plantNoise(index, 101) * palette.length)]).multiplyScalar(.87 + plantNoise(index, 406) * .27));
    }
    mesh.instanceMatrix.needsUpdate = true;
    if (mesh.instanceColor) mesh.instanceColor.needsUpdate = true;
    mesh.computeBoundingSphere();
    if (mesh.boundingSphere) mesh.boundingSphere.radius += 0.45;
    root.add(mesh);
    return mesh;
  }

  function update(camera: T.PerspectiveCamera, now: number, traveling = false) {
    const low = isLow();
    const fast = low && traveling;
    const near = low ? 32 : 40;
    const far = low ? 66 : 86;
    const budget = low ? 52 : 92;
    nearFade.value = fast ? 9 : low ? 38 : 49;
    farFade.value = fast ? 22 : low ? 62 : 82;
    camera.getWorldDirection(direction);
    const changed = fast !== lastTravel || camera.position.distanceToSquared(lastCamera) > 1.4 ** 2 || direction.dot(lastDirection) < 0.996 || now - lastUpdate > .65;
    if (changed) {
      revision++;
      projection.multiplyMatrices(camera.projectionMatrix, camera.matrixWorldInverse);
      frustum.setFromProjectionMatrix(projection);
      const row = Math.floor((camera.position.z - FIELD_BACK) / CHUNK_SIZE);
      const column = Math.floor((camera.position.x - fieldLeft(camera.position.z)) / CHUNK_SIZE);
      const radius = Math.ceil(far / CHUNK_SIZE) + 2;
      visible = [];
      if (camera.position.y < far + 5) {
        for (let r = Math.max(0, row - radius); r <= Math.min(CHUNK_COLUMNS - 1, row + radius); r++) {
          for (let c = Math.max(0, column - radius - 4); c <= Math.min(CHUNK_COLUMNS - 1, column + radius + 4); c++) {
            const [x, z] = fieldPoint((c + .5) / CHUNK_COLUMNS, (r + .5) / CHUNK_COLUMNS);
            sphere.center.set(x, .8, z);
            sphere.radius = 10;
            const distance = camera.position.distanceTo(sphere.center);
            if (distance > far || (distance > 13 && !frustum.intersectsSphere(sphere))) continue;
            visible.push({ id: r * CHUNK_COLUMNS + c, lod: !fast && distance < near ? 0 : 1, distance });
          }
        }
      }
      visible.sort((a, b) => a.distance - b.distance);
      visible.length = Math.min(visible.length, budget);
      lastCamera.copy(camera.position);
      lastDirection.copy(direction);
      lastTravel = fast;
      lastUpdate = now;
    }
    for (const entry of cache.values()) entry.mesh.visible = false;
    let created = 0;
    const buildBudget = firstLoad ? 12 : 3;
    let instances = 0;
    let chunks = 0;
    for (const candidate of visible) {
      let chunk = cache.get(candidate.id);
      if ((!chunk || chunk.lod !== candidate.lod) && created < buildBudget) {
        const replacement = build(candidate.id, candidate.lod);
        if (chunk) { chunk.mesh.removeFromParent(); chunk.mesh.dispose(); }
        chunk = { mesh: replacement, lod: candidate.lod, touched: revision };
        cache.set(candidate.id, chunk);
        created++;
      }
      if (chunk) {
        chunk.mesh.visible = true;
        chunk.touched = revision;
        chunks++;
        instances += chunk.mesh.count;
      }
    }
    firstLoad = false;
    const maxCache = budget + 20;
    if (cache.size > maxCache) {
      const unused = [...cache.entries()].filter(([, chunk]) => !chunk.mesh.visible).sort(([, a], [, b]) => a.touched - b.touched);
      for (const [id, chunk] of unused) {
        if (cache.size <= maxCache) break;
        chunk.mesh.removeFromParent();
        chunk.mesh.dispose();
        cache.delete(id);
      }
    }
    stats = { chunks, instances, cached: cache.size, budget, quality: low ? 'low' : 'high' };
  }

  return {
    update,
    getStats: () => stats,
    setQuality(value: FieldQuality) { quality = value; lastUpdate = -10; },
    setHarvested(next: Set<number>) {
      for (const index of harvested) if (!next.has(index)) pixels[index] = 0;
      for (const index of next) if (index >= 0 && index < CROP_TOTAL) pixels[index] = 255;
      harvested = next;
      harvestMap.needsUpdate = true;
    },
    dispose() {
      for (const chunk of cache.values()) chunk.mesh.dispose();
      cache.clear();
      stems.dispose();
      crossed.dispose();
      simple.dispose();
      geometry.dispose();
      material.dispose();
      canopyMaterial.dispose();
      harvestMap.dispose();
      cover.dispose();
      root.removeFromParent();
    },
  };
}