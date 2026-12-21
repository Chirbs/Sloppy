import * as T from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { loadArt, makeGrass, makeGround, makeMaterials, makeSky, makeTrees, shadowTexture, softShadow, terrainY } from './art';
import { cropAt, cropCenter, FARM, FIELD_BACK, FIELD_FRONT, FIELD_RIGHT, fieldLeft, fieldRight, MARKERS, random, type FieldQuality, type FieldStats, type Hit, type LandmarkId, type MarkerId, type ViewState } from './data';
import { createWheatField } from './field';
import { box, standard, V } from './mesh';
import { makeBalloon, makeFences, makeFlowers, makeHay, makeTractor, makeTrough } from './props';
import { makeBarn, makeBarnyardDetails, makeHouse, makeShed, makeSilo, makeWindmill } from './structures';

type Callbacks = {
  hit: (hit: Hit | null) => void;
  hover: (hit: Hit | null) => void;
  view: (view: ViewState) => void;
  stats: (stats: FieldStats) => void;
  marker: (id: MarkerId, x: number, y: number, visible: boolean) => void;
  lost: () => void;
};

export type FarmWorld = {
  focus: (id: LandmarkId) => void;
  resetView: () => void;
  overview: () => void;
  travelTo: (x: number, z: number) => void;
  setQuality: (quality: FieldQuality) => void;
  setPaused: (paused: boolean) => void;
  setHarvested: (set: Set<number>) => void;
  harvestBurst: (index: number) => void;
  interact: (id: LandmarkId, active: boolean) => void;
  steer: (key: string) => void;
  capture: () => Promise<Blob | null>;
  dispose: () => void;
};

export async function createFarm(host: HTMLElement, callbacks: Callbacks, signal: AbortSignal): Promise<FarmWorld> {
  const art = await loadArt();
  const checkAbort = () => {
    if (signal.aborted) {
      for (const tex of Object.values(art)) tex.dispose();
      throw new DOMException('Farm initialization was cancelled.', 'AbortError');
    }
  };
  checkAbort();

  let renderer: T.WebGLRenderer;
  try {
    renderer = new T.WebGLRenderer({ antialias: true, alpha: false, powerPreference: 'high-performance' });
  } catch (error) {
    for (const tex of Object.values(art)) tex.dispose();
    throw error;
  }
  const gl = renderer.getContext() as WebGL2RenderingContext;
  const gpu = gl.getExtension('WEBGL_debug_renderer_info');
  const software = gpu ? /swiftshader|llvmpipe|software/i.test(String(gl.getParameter(gpu.UNMASKED_RENDERER_WEBGL))) : false;
  renderer.setPixelRatio(Math.min(devicePixelRatio, software ? 0.75 : 1.5));
  renderer.toneMapping = T.ACESFilmicToneMapping;
  renderer.toneMappingExposure = 1.04;
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = T.PCFShadowMap;
  renderer.shadowMap.autoUpdate = false;
  renderer.shadowMap.needsUpdate = true;
  const canvas = renderer.domElement;
  canvas.setAttribute('aria-label', 'Интерактивная 3D-ферма. Перетаскивайте для обзора, WASD для перемещения, клик для взаимодействия.');
  canvas.tabIndex = 0;
  host.append(canvas);

  const scene = new T.Scene();
  const fog = new T.Fog(0xa9a58c, 170, 1050);
  scene.fog = fog;
  const camera = new T.PerspectiveCamera(46.4, 1, 0.16, 2400);
  const controls = new OrbitControls(camera, canvas);
  controls.enableDamping = true;
  controls.dampingFactor = 0.082;
  controls.rotateSpeed = 0.64;
  controls.zoomSpeed = 0.82;
  controls.panSpeed = 0.72;
  controls.enablePan = true;
  controls.screenSpacePanning = false;
  controls.minDistance = 6.8;
  controls.maxDistance = 880;
  controls.minPolarAngle = 0.24;
  controls.maxPolarAngle = Math.PI / 2 + 0.05;
  controls.maxTargetRadius = 1050;
  controls.cursor.set(0, 2.9, -0.8);
  canvas.style.cursor = 'grab';
  const homePosition = () => host.clientWidth / Math.max(1, host.clientHeight) < 0.76 ? V(4.0, 5.72, 28.5) : V(-1.8, 5.93, 25.95);
  const homeTarget = () => host.clientWidth / Math.max(1, host.clientHeight) < 0.76 ? V(3.20, 2.72, -11.3) : V(0.03, 2.47, -11.3);
  camera.position.copy(homePosition());
  controls.target.copy(homeTarget());
  controls.update();

  const sun = new T.DirectionalLight(0xffe4b1, 2.33);
  sun.position.set(-33, 21, 21);
  sun.target.position.set(0, 1, -6);
  sun.castShadow = true;
  sun.shadow.mapSize.set(software ? 1024 : 1536, software ? 1024 : 1536);
  sun.shadow.camera.left = -32;
  sun.shadow.camera.right = 32;
  sun.shadow.camera.top = 34;
  sun.shadow.camera.bottom = -28;
  sun.shadow.camera.near = 1;
  sun.shadow.camera.far = 115;
  sun.shadow.bias = -0.00029;
  sun.shadow.normalBias = 0.036;
  sun.shadow.radius = 3;
  scene.add(sun, sun.target, new T.HemisphereLight(0xddecff, 0xa28655, 1.45), new T.AmbientLight(0xe9d4b9, 0.17));

  const shade = shadowTexture();
  const time = { value: 0 };
  const sky = makeSky(scene, art.valley);
  makeGround(scene);
  const mats = makeMaterials();
  const field = createWheatField(scene, art.wheat, time, software || host.clientWidth < 700);
  makeGrass(scene, time);
  const house = makeHouse(scene, mats);
  const windmill = makeWindmill(scene, mats);
  const barn = makeBarn(scene, mats);
  const silo = makeSilo(scene, mats);
  const tractor = makeTractor(scene, mats);
  const hay = makeHay(scene, mats);
  const shed = makeShed(scene, mats);
  const balloon = makeBalloon(scene, mats);
  const gate = makeFences(scene, mats);
  const trough = makeTrough(scene, mats);
  const orchard = makeTrees(scene, mats, art.canopy, shade);
  makeBarnyardDetails(scene, mats);
  makeFlowers(scene, mats);

  for (const [x, z, w, d, f] of [[FARM.barn.x, FARM.barn.z, 18, 12, 0.50], [FARM.house.x, FARM.house.z + 1, 14, 12, 0.50], [FARM.silo.x, FARM.silo.z, 7, 5, 0.48], [FARM.windmill.x, FARM.windmill.z, 7, 6, 0.38], [FARM.shed.x, FARM.shed.z, 10, 7.5, 0.45], [FARM.hay.x + 1, FARM.hay.z, 6, 3.5, 0.5]]) {
    softShadow(scene, shade, x, z, w, d, f);
  }
  const tractorShadow = softShadow(scene, shade, FARM.tractor.x, FARM.tractor.z, 5.4, 3.5, 0.62);

  const rng = random(394);
  const pollen = new Float32Array(78 * 3);
  const dustPos = Array.from({ length: 78 }, () => [rng() * 48 - 23, 0.9 + rng() * 5.8, 21 - rng() * 33, rng() * Math.PI * 2]);
  const dustGeometry = new T.BufferGeometry();
  const dustAttribute = new T.BufferAttribute(pollen, 3).setUsage(T.DynamicDrawUsage);
  dustGeometry.setAttribute('position', dustAttribute);
  const dust = new T.Points(dustGeometry, new T.PointsMaterial({ size: 0.068, color: 0xfad799, map: shade, transparent: true, opacity: 0.43, depthWrite: false, toneMapped: false }));
  dust.frustumCulled = false;
  scene.add(dust);

  const debris = new T.InstancedMesh(new T.IcosahedronGeometry(1, 0), standard(0xffffff), 100);
  debris.instanceMatrix.setUsage(T.DynamicDrawUsage);
  debris.frustumCulled = false;
  debris.count = 0;
  scene.add(debris);
  const particles: { at: T.Vector3; vel: T.Vector3; age: number; life: number; radius: number; color: number; kind: 'straw' | 'apple' }[] = [];
  const dummy = new T.Object3D();
  const palette = [0xf9ca65, 0xe8a644, 0xffdfa1, 0xc8973f];
  const particleColor = new T.Color();
  function harvestBurst(index: number) {
    const [x, z] = cropCenter(index);
    for (let i = 0; i < 26; i++) particles.push({ at: V(x + (rng() - 0.50) * 3.3, 0.75 + rng() * 0.9, z + (rng() - 0.50) * 2.09), vel: V((rng() - 0.5) * 1.8, 0.73 + rng() * 2.72, (rng() - 0.5) * 1.65), age: 0, life: 0.62 + rng() * 0.86, radius: 0.038 + rng() * 0.061, color: palette[i % palette.length], kind: 'straw' });
  }

  const hitMaterial = new T.MeshBasicMaterial({ visible: false });
  const volumes: T.Mesh[] = [];
  function clickZone(id: LandmarkId, parent: T.Object3D, w: number, h: number, d: number, x: number, y: number, z: number) {
    const zone = box(parent, hitMaterial, w, h, d, x, y, z);
    zone.userData.landmark = id;
    volumes.push(zone);
  }
  clickZone('house', house.root, 9.36, 5.3, 6.81, 0.23, 2.7, 0.65);
  clickZone('house', house.root, 4.3, 2.02, 5.91, 0, 5.68, 0);
  clickZone('barn', barn.root, 10.6, 4.4, 8.41, 0, 2.25, 0);
  clickZone('barn', barn.root, 7.52, 2.42, 8.41, 0, 5.65, 0);
  clickZone('barn', barn.root, 3.7, 1.68, 8.4, 0, 7.46, 0);
  clickZone('windmill', windmill.root, 2.01, 9.05, 2.24, 0.0, 4.59, 0);
  clickZone('windmill', windmill.root, 4.26, 4.27, 0.73, 0.0, 10.40, 0.73);
  clickZone('silo', silo, 2.91, 8.80, 2.65, 0, 4.43, 0);
  clickZone('tractor', tractor.root, 4.01, 2.48, 2.35, -0.03, 1.24, 0);
  clickZone('hay', hay.root, 3.62, 1.40, 2.05, 0.96, 0.70, -0.26);
  clickZone('gate', gate, 2.36, 1.10, 0.19, 1.13, 0.57, 0);
  clickZone('orchard', orchard, 1.74, 5.06, 1.80, 0, 2.54, 0);
  clickZone('orchard', orchard, 8.63, 5.52, 7.82, 0, 7.43, 0);
  clickZone('trough', trough.root, 2.09, 0.69, 0.97, 0, 0.349, 0);
  clickZone('shed', shed.root, 6.30, 3.68, 4.51, 0, 1.86, 0);
  clickZone('balloon', balloon, 2.6, 3.1, 2.6, 0, 0.08, 0);

  const ray = new T.Raycaster();
  const mouse = new T.Vector2();
  const contact = new T.Vector3();
  const fieldSurface = new T.Plane(V(0, 1, 0), -0.98);
  function sample(cx: number, cy: number): Hit | null {
    const bounds = canvas.getBoundingClientRect();
    mouse.set((cx - bounds.left) / bounds.width * 2 - 1, -(cy - bounds.top) / bounds.height * 2 + 1);
    ray.setFromCamera(mouse, camera);
    const [object] = ray.intersectObjects(volumes, false);
    if (ray.ray.intersectPlane(fieldSurface, contact)) {
      const crop = cropAt(contact.x, contact.z);
      if (crop >= 0 && contact.distanceTo(camera.position) < 100 && (!object || contact.distanceTo(camera.position) < object.distance)) return { id: 'wheat', crop };
    }
    return object ? { id: object.object.userData.landmark as LandmarkId } : null;
  }

  let down: { x: number; y: number; id: number; moved: boolean } | null = null;
  let lastPoint: { x: number; y: number } | null = null;
  let lastHover: Hit | null = null;
  let transition: { from: T.Vector3; toward: T.Vector3; targetFrom: T.Vector3; targetTo: T.Vector3; t: number } | null = null;
  const setHover = (hit: Hit | null) => {
    canvas.style.cursor = down?.moved ? 'grabbing' : hit ? 'pointer' : 'grab';
    if (lastHover?.id !== hit?.id || lastHover?.crop !== hit?.crop) callbacks.hover(hit);
    lastHover = hit;
  };
  const onDown = (event: PointerEvent) => {
    if (down !== null) { down.moved = true; return; }
    down = { x: event.clientX, y: event.clientY, id: event.pointerId, moved: event.button !== 0 };
  };
  const onMove = (event: PointerEvent) => {
    if (down && Math.hypot(event.clientX - down.x, event.clientY - down.y) > 5.5) {
      down.moved = true;
      canvas.style.cursor = 'grabbing';
    }
    lastPoint = event.pointerType === 'touch' ? null : { x: event.clientX, y: event.clientY };
  };
  const onUp = (event: PointerEvent) => {
    if (!down || down.id !== event.pointerId) return;
    const move = down.moved || Math.hypot(event.clientX - down.x, event.clientY - down.y) > 5.5;
    down = null;
    if (!move) callbacks.hit(sample(event.clientX, event.clientY));
    canvas.style.cursor = 'grab';
  };
  const onLeave = () => { lastPoint = null; setHover(null); };
  const onCancel = () => { down = null; onLeave(); };
  const onStart = () => { transition = null; };
  const onLost = (event: Event) => { event.preventDefault(); callbacks.lost(); };
  canvas.addEventListener('pointerdown', onDown);
  canvas.addEventListener('pointerup', onUp);
  canvas.addEventListener('pointermove', onMove);
  canvas.addEventListener('pointerleave', onLeave);
  canvas.addEventListener('pointercancel', onCancel);
  canvas.addEventListener('webglcontextlost', onLost);
  controls.addEventListener('start', onStart);

  let w = 1;
  let h = 1;
  const resize = () => {
    w = Math.max(1, host.clientWidth);
    h = Math.max(1, host.clientHeight);
    camera.aspect = w / h;
    camera.fov = T.MathUtils.lerp(60.5, 46.4, T.MathUtils.smoothstep(camera.aspect, 0.45, 1.14));
    camera.updateProjectionMatrix();
    renderer.setSize(w, h, false);
  };
  const observer = new ResizeObserver(resize);
  observer.observe(host);
  resize();

  const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  const flags: Partial<Record<LandmarkId, boolean>> = {};
  const markerLocations: Record<MarkerId, T.Vector3> = {
    house: V(FARM.house.x + 1.46, 6.45, FARM.house.z + 2.89),
    windmill: V(FARM.windmill.x + 1.91, 8.10, FARM.windmill.z + 1.25),
    barn: V(FARM.barn.x + 1.88, 7.74, FARM.barn.z + 3.9),
    wheat: V(FARM.wheat.x - 3.60, 1.64, FARM.wheat.z),
  };
  const track = new T.CatmullRomCurve3([V(FARM.tractor.x, 0, FARM.tractor.z), V(11.5, 0, -3.97), V(10.25, 0, -5.42), V(13.4, 0, -6.06), V(17.0, 0, -5.51), V(22.63, 0, -4.89), V(23.32, 0, -3.64), V(19.9, 0, -3.34)], true);
  const trackLength = track.getLength();
  let traveled = 0;
  let spin = 0.44;
  let hayTurn = 0;
  let splash = -10;
  let shake = -10;
  let wave = -10;
  const v = new T.Vector3();
  const ahead = new T.Vector3();
  let prevView: ViewState | null = null;
  let lastHoverAt = 0;
  let lastStatsAt = 0;
  let previousStats = '';
  let lastShadow = 0;
  let shadowDuration = 0;
  let then = performance.now();
  let frameId = 0;
  let frameDelay = 0;
  let gpuFence: WebGLSync | null = null;
  let disposed = false;
  let paused = false;
  const keys = new Set<string>();
  const forward = new T.Vector3();
  const right = new T.Vector3();
  const movement = new T.Vector3();
  const up = V(0, 1, 0);
  const clearKeys = () => keys.clear();
  const onKeyDown = (event: KeyboardEvent) => {
    if (paused || event.ctrlKey || event.metaKey || event.altKey || document.querySelector('dialog[open]')) return;
    if (event.target instanceof HTMLElement && ['INPUT', 'TEXTAREA', 'SELECT'].includes(event.target.tagName)) return;
    if (['KeyW', 'KeyA', 'KeyS', 'KeyD', 'ShiftLeft', 'ShiftRight'].includes(event.code)) {
      event.preventDefault();
      keys.add(event.code);
      transition = null;
    }
  };
  const onKeyUp = (event: KeyboardEvent) => keys.delete(event.code);
  window.addEventListener('keydown', onKeyDown);
  window.addEventListener('keyup', onKeyUp);
  window.addEventListener('blur', clearKeys);

  function nextFrame(delay = 0) {
    if (delay) frameDelay = window.setTimeout(() => { frameId = requestAnimationFrame(animate); }, delay);
    else frameId = requestAnimationFrame(animate);
  }

  function animate(now: number) {
    if (disposed) return;
    // Don't let a software renderer queue frames faster than it can present them.
    if (gpuFence) {
      if (gl.clientWaitSync(gpuFence, 0, 0) === gl.TIMEOUT_EXPIRED) { nextFrame(26); return; }
      gl.deleteSync(gpuFence);
      gpuFence = null;
    }
    if (paused || document.hidden) { then = now; nextFrame(180); return; }
    const elapsed = (now - then) * 0.001;
    const dt = Math.min(0.14, elapsed);
    then = now;
    time.value += dt;
    const t = time.value;
    const motion = reducedMotion ? 0.25 : 1;
    let arrived = false;
    if (transition) {
      transition.t += Math.min(0.35, elapsed) * (reducedMotion ? 4 : 1.45);
      const progress = T.MathUtils.smoothstep(transition.t, 0, 1);
      camera.position.lerpVectors(transition.from, transition.toward, progress);
      controls.target.lerpVectors(transition.targetFrom, transition.targetTo, progress);
      if (progress >= 1) { transition = null; arrived = true; }
    }
    controls.update();
    if (keys.size) {
      camera.getWorldDirection(forward);
      forward.y = 0;
      forward.normalize();
      right.crossVectors(forward, up).normalize();
      movement.set(0, 0, 0);
      if (keys.has('KeyW')) movement.add(forward);
      if (keys.has('KeyS')) movement.sub(forward);
      if (keys.has('KeyD')) movement.add(right);
      if (keys.has('KeyA')) movement.sub(right);
      if (movement.lengthSq() > 0) {
        movement.normalize().multiplyScalar(dt * (keys.has('ShiftLeft') || keys.has('ShiftRight') ? 48 : 14));
        const x = T.MathUtils.clamp(camera.position.x + movement.x, -75, FIELD_RIGHT + 55);
        const z = T.MathUtils.clamp(camera.position.z + movement.z, -80, FIELD_FRONT + (camera.position.y > 70 ? 650 : 55));
        movement.set(x - camera.position.x, 0, z - camera.position.z);
        camera.position.add(movement);
        controls.target.add(movement);
        controls.update();
      }
    }
    const floor = terrainY(camera.position.x, camera.position.z) + 1.65;
    if (camera.position.y < floor) {
      camera.position.y = floor;
      camera.lookAt(controls.target);
    }
    camera.updateMatrixWorld();
    sky.position.copy(camera.position);
    const aerial = T.MathUtils.smoothstep(camera.position.y, 65, 180);
    fog.near = T.MathUtils.lerp(170, 1250, aerial);
    fog.far = T.MathUtils.lerp(1050, 3200, aerial);

    spin = T.MathUtils.damp(spin, flags.windmill ? 0 : 0.51, 2.4, dt);
    windmill.rotor.rotation.z -= spin * dt * motion;
    windmill.head.rotation.y = Math.sin(t * 0.7) * 0.037 * motion;
    barn.left.rotation.y = T.MathUtils.damp(barn.left.rotation.y, flags.barn ? -1.37 : -0.16, 5.1, dt);
    barn.right.rotation.y = -barn.left.rotation.y;
    gate.rotation.y = T.MathUtils.damp(gate.rotation.y, flags.gate ? 1.31 : 0, 5.2, dt);
    house.light.emissiveIntensity = T.MathUtils.damp(house.light.emissiveIntensity, flags.house ? 0.012 : 0.67, 6, dt);
    house.porchLamp.emissiveIntensity = T.MathUtils.damp(house.porchLamp.emissiveIntensity, flags.house ? 0.012 : 2.1, 6, dt);
    shed.light.emissiveIntensity = T.MathUtils.damp(shed.light.emissiveIntensity, flags.shed ? 2.45 : 0.03, 5.2, dt);
    const wobble = Math.max(0, 1 - (t - shake) / 1.45);
    orchard.rotation.z = Math.sin(t * 1.3) * 0.0037 * motion + Math.sin((t - shake) * 15.7) * wobble * 0.038;
    orchard.rotation.x = Math.sin((t - shake) * 12) * wobble * 0.021;
    const lift = Math.sin(Math.min(Math.PI, Math.max(0, t - wave) * 1.37));
    balloon.position.set(FARM.balloon.x + Math.sin(t * 0.38) * 1.49 * motion, 21.85 + Math.sin(t * 0.75) * 0.48 * motion + lift * 1.85, FARM.balloon.z + Math.cos(t * 0.41) * 0.76 * motion);
    balloon.rotation.z = Math.sin(t * 0.70) * 0.062 * motion;
    hay.roll.rotation.z = T.MathUtils.damp(hay.roll.rotation.z, hayTurn, 4.4, dt);
    hay.roll.position.x = 0.34 + Math.sin(hay.roll.rotation.z) * 0.60;
    if (flags.tractor) {
      traveled += dt * 1.43;
      const progress = (traveled / trackLength) % 1;
      track.getPointAt(progress, tractor.root.position);
      track.getTangentAt(progress, v);
      const heading = Math.atan2(v.z, -v.x);
      const angle = Math.atan2(Math.sin(heading - tractor.root.rotation.y), Math.cos(heading - tractor.root.rotation.y));
      tractor.root.rotation.y += angle * Math.min(1, dt * 5);
      for (const wheel of tractor.wheels) wheel.group.rotation.z += dt * 1.43 / wheel.radius;
      tractorShadow.position.set(tractor.root.position.x, 0.035, tractor.root.position.z);
      tractorShadow.rotation.z = -tractor.root.rotation.y;
    }
    trough.ripples.forEach((ripple, i) => {
      const r = (t - splash - i * 0.15) / 0.97;
      ripple.visible = r >= 0 && r < 1;
      if (ripple.visible) {
        ripple.scale.set(r * 1.65, 1, r * 0.84);
        ripple.material.opacity = (1 - r) * 0.57;
      }
    });
    if ((flags.tractor || shadowDuration > t) && t - lastShadow > 0.16) {
      renderer.shadowMap.needsUpdate = true;
      lastShadow = t;
    }

    if (particles.length) {
      for (let i = particles.length - 1; i >= 0; i--) {
        const p = particles[i];
        p.age += dt;
        if (p.age >= p.life) { particles.splice(i, 1); continue; }
        p.at.addScaledVector(p.vel, dt);
        p.vel.y -= dt * (p.kind === 'apple' ? 8.5 : 3.12);
        if (p.at.y < 0.09) {
          p.at.y = 0.09;
          p.vel.y = -p.vel.y * 0.27;
          p.vel.x *= 0.74;
          p.vel.z *= 0.74;
        }
      }
      debris.count = Math.min(particles.length, 100);
      for (let i = 0; i < debris.count; i++) {
        const p = particles[i];
        const size = p.radius * Math.min(1, (p.life - p.age) * 3);
        dummy.position.copy(p.at);
        dummy.scale.set(size, p.kind === 'straw' ? size * 2.8 : size, size);
        dummy.rotation.set(p.age * 3.8, i * 0.51, p.age * 7 + i);
        dummy.updateMatrix();
        debris.setMatrixAt(i, dummy.matrix);
        debris.setColorAt(i, particleColor.setHex(p.color));
      }
      debris.instanceMatrix.needsUpdate = true;
      if (debris.instanceColor) debris.instanceColor.needsUpdate = true;
    } else debris.count = 0;
    for (let i = 0; i < dustPos.length; i++) {
      const [x, y, z, phase] = dustPos[i];
      dustAttribute.setXYZ(i, x + Math.cos(phase + t * 0.37) * 0.60, y + Math.sin(phase + t * 0.85) * 0.31, z + Math.cos(phase - t * 0.52) * 0.46);
    }
    dustAttribute.needsUpdate = true;

    field.update(camera, t, transition !== null || keys.size > 0);
    renderer.render(scene, camera);
    if (software) {
      gpuFence = gl.fenceSync(gl.SYNC_GPU_COMMANDS_COMPLETE, 0);
      gl.flush();
    }

    camera.getWorldDirection(ahead);
    for (const id of MARKERS) {
      const point = markerLocations[id];
      const inFront = v.copy(point).sub(camera.position).dot(ahead) > 0.7;
      v.copy(point).project(camera);
      const x = (v.x + 1) * w / 2;
      const y = (1 - v.y) * h / 2;
      callbacks.marker(id, x, y, inFront && point.distanceTo(camera.position) < 115 && x > 36 && x < w - 36 && y > 65 && y < h - 105);
    }
    const view = { x: camera.position.x, z: camera.position.z, heading: Math.atan2(ahead.x, -ahead.z) * 180 / Math.PI, altitude: camera.position.y };
    if (arrived || !prevView || Math.hypot(view.x - prevView.x, view.z - prevView.z) > 0.16 || Math.abs(view.heading - prevView.heading) > 0.46) {
      callbacks.view(view);
      prevView = view;
    }
    if (now - lastStatsAt > 700) {
      const stats = field.getStats();
      const snapshot = JSON.stringify(stats);
      if (snapshot !== previousStats) { callbacks.stats(stats); previousStats = snapshot; }
      lastStatsAt = now;
    }
    if (!down && lastPoint && now - lastHoverAt > 80) {
      setHover(sample(lastPoint.x, lastPoint.y));
      lastHoverAt = now;
    }
    nextFrame(software ? (down || transition ? 22 : 84) : 0);
  }

  const fly = (toward: T.Vector3, targetTo: T.Vector3) => {
    const from = camera.position.clone();
    const targetFrom = controls.target.clone();
    // Clear residual drag so the camera settles exactly at its new target.
    controls.enableDamping = false;
    controls.update();
    camera.position.copy(from);
    controls.target.copy(targetFrom);
    controls.update();
    controls.enableDamping = true;
    transition = { from, toward, targetFrom, targetTo, t: 0 };
  };
  animate(performance.now());

  return {
    resetView: () => fly(homePosition(), homeTarget()),
    overview: () => fly(V(285, 510, 930), V(245, .8, 245)),
    travelTo(x, z) {
      const targetZ = T.MathUtils.clamp(z, FIELD_BACK + 1, FIELD_FRONT - 1);
      const targetX = T.MathUtils.clamp(x, fieldLeft(targetZ) + 1, fieldRight(targetZ) - 1);
      fly(V(targetX + .8, 5.5, Math.min(FIELD_FRONT + 30, targetZ + 14)), V(targetX, 1.25, targetZ));
    },
    setQuality: (quality) => field.setQuality(quality),
    setPaused(value) { paused = value; keys.clear(); },
    focus(id) {
      const { x, z } = FARM[id];
      if (id === 'wheat') fly(V(6.1, 4.6, 23.65), V(4.9, 1.53, 7.21));
      else if (id === 'windmill') fly(V(x - 0.7, 5.5, z + 18.3), V(x, 5.82, z));
      else if (id === 'balloon') fly(V(x + 4.2, 23.9, z + 17.8), V(x, 21.74, z));
      else {
        const xx = id === 'tractor' ? tractor.root.position.x : x;
        const zz = id === 'tractor' ? tractor.root.position.z : z;
        const distant = ['house', 'barn', 'silo', 'orchard'].includes(id);
        fly(V(xx + 2.65, distant ? 5.28 : 3.17, zz + (distant ? 18.2 : 9.4)), V(xx, distant ? (id === 'silo' ? 4.37 : 3.20) : 1.25, zz));
      }
    },
    setHarvested: (set) => field.setHarvested(set),
    harvestBurst,
    interact(id, active) {
      flags[id] = active;
      if (id === 'trough') splash = time.value;
      if (id === 'balloon') wave = time.value;
      if (id === 'barn' || id === 'gate' || id === 'hay') shadowDuration = time.value + 1.4;
      if (id === 'hay') hayTurn -= Math.PI * 0.72;
      if (id === 'orchard') {
        shake = time.value;
        for (let i = 0; i < 11; i++) particles.push({ at: V(FARM.orchard.x + (rng() - 0.50) * 3.85, 5.67 + rng() * 1.63, FARM.orchard.z + (rng() - 0.5) * 3.2), vel: V((rng() - 0.5) * 0.9, rng() * 0.30, rng() * 0.95), age: 0, life: 7.5, radius: 0.09 + rng() * 0.05, color: i % 3 === 0 ? 0xbca742 : 0xb84d2d, kind: 'apple' });
      }
    },
    steer(key) {
      transition = null;
      if (key === 'ArrowLeft') controls.rotateLeft(-0.105);
      if (key === 'ArrowRight') controls.rotateLeft(0.105);
      if (key === 'ArrowUp') controls.rotateUp(0.087);
      if (key === 'ArrowDown') controls.rotateUp(-0.087);
      if (key === '+' || key === '=') controls.dollyIn(1.105);
      if (key === '-') controls.dollyOut(1.105);
    },
    capture() {
      return new Promise((resolve) => {
        renderer.render(scene, camera);
        canvas.toBlob(resolve, 'image/png');
      });
    },
    dispose() {
      if (disposed) return;
      disposed = true;
      window.clearTimeout(frameDelay);
      cancelAnimationFrame(frameId);
      if (gpuFence) gl.deleteSync(gpuFence);
      observer.disconnect();
      controls.dispose();
      field.dispose();
      window.removeEventListener('keydown', onKeyDown);
      window.removeEventListener('keyup', onKeyUp);
      window.removeEventListener('blur', clearKeys);
      canvas.removeEventListener('pointerdown', onDown);
      canvas.removeEventListener('pointerup', onUp);
      canvas.removeEventListener('pointermove', onMove);
      canvas.removeEventListener('pointerleave', onLeave);
      canvas.removeEventListener('pointercancel', onCancel);
      canvas.removeEventListener('webglcontextlost', onLost);
      const geometries = new Set<T.BufferGeometry>();
      const materials = new Set<T.Material>(Object.values(mats));
      const textures = new Set<T.Texture>([...Object.values(art), shade]);
      scene.traverse((object) => {
        if (object instanceof T.InstancedMesh) object.dispose();
        if (object instanceof T.Mesh || object instanceof T.Points) {
          geometries.add(object.geometry);
          const assigned = ([] as T.Material[]).concat(object.material);
          assigned.forEach((m) => materials.add(m));
        }
      });
      geometries.forEach((g) => g.dispose());
      materials.forEach((m) => {
        for (const value of Object.values(m)) if (value instanceof T.Texture) textures.add(value);
        m.dispose();
      });
      textures.forEach((tex) => tex.dispose());
      sun.shadow.dispose();
      renderer.dispose();
      renderer.forceContextLoss();
      canvas.remove();
    },
  };
}