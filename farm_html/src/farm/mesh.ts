import * as T from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

export type Material = T.MeshStandardMaterial;
export const V = (x: number, y: number, z: number) => new T.Vector3(x, y, z);

export function standard(color: T.ColorRepresentation, params: T.MeshStandardMaterialParameters = {}) {
  return new T.MeshStandardMaterial({ color, roughness: 0.88, ...params });
}

export function mesh(parent: T.Object3D, geometry: T.BufferGeometry, material: T.Material, x = 0, y = 0, z = 0) {
  const result = new T.Mesh(geometry, material);
  result.position.set(x, y, z);
  parent.add(result);
  return result;
}

export const box = (parent: T.Object3D, mat: T.Material, w: number, h: number, d: number, x: number, y: number, z: number) =>
  mesh(parent, new T.BoxGeometry(w, h, d), mat, x, y, z);

export const cylinder = (parent: T.Object3D, mat: T.Material, r1: number, r2: number, h: number, x: number, y: number, z: number, sides = 12) =>
  mesh(parent, new T.CylinderGeometry(r1, r2, h, sides), mat, x, y, z);

export function beam(parent: T.Object3D, mat: T.Material, a: T.Vector3, b: T.Vector3, w: number, depth = w) {
  const c = a.clone().lerp(b, 0.5);
  const result = box(parent, mat, w, a.distanceTo(b), depth, c.x, c.y, c.z);
  result.quaternion.setFromUnitVectors(V(0, 1, 0), b.clone().sub(a).normalize());
  return result;
}

export function pole(parent: T.Object3D, mat: T.Material, a: T.Vector3, b: T.Vector3, r1: number, r2 = r1, sides = 8) {
  const c = a.clone().lerp(b, 0.5);
  const result = cylinder(parent, mat, r2, r1, a.distanceTo(b), c.x, c.y, c.z, sides);
  result.quaternion.setFromUnitVectors(V(0, 1, 0), b.clone().sub(a).normalize());
  return result;
}

export function group(parent: T.Object3D, x = 0, y = 0, z = 0) {
  const result = new T.Group();
  result.position.set(x, y, z);
  parent.add(result);
  return result;
}

export function batch(parent: T.Group, cast = true, receive = true) {
  const buckets = new Map<T.Material, T.BufferGeometry[]>();
  parent.updateWorldMatrix(true, true);
  const inverse = parent.matrixWorld.clone().invert();
  parent.traverse((child) => {
    if (!(child instanceof T.Mesh) || Array.isArray(child.material)) return;
    const geometry = child.geometry.index ? child.geometry.toNonIndexed() : child.geometry.clone();
    geometry.applyMatrix4(inverse.clone().multiply(child.matrixWorld));
    if (!buckets.has(child.material)) buckets.set(child.material, []);
    buckets.get(child.material)!.push(geometry);
    child.geometry.dispose();
  });
  parent.clear();
  for (const [material, geometries] of buckets) {
    const geometry = mergeGeometries(geometries);
    geometries.forEach((source) => source.dispose());
    if (!geometry) continue;
    const merged = mesh(parent, geometry, material);
    merged.castShadow = cast;
    merged.receiveShadow = receive;
  }
}

type Point = readonly [number, number];

export function facade(parent: T.Object3D, mat: T.Material, points: readonly Point[], z: number, hole?: readonly Point[]) {
  const shape = new T.Shape(points.map(([x, y]) => new T.Vector2(x, y)));
  if (hole) shape.holes.push(new T.Path(hole.map(([x, y]) => new T.Vector2(x, y))));
  const geometry = new T.ShapeGeometry(shape);
  geometry.computeBoundingBox();
  const { min, max } = geometry.boundingBox!;
  const uv = geometry.getAttribute('uv');
  for (let i = 0; i < uv.count; i++) {
    uv.setXY(i, (uv.getX(i) - min.x) / (max.x - min.x), (uv.getY(i) - min.y) / (max.y - min.y));
  }
  return mesh(parent, geometry, mat, 0, 0, z);
}

export function roofPanel(parent: T.Object3D, mat: T.Material, a: Point, b: Point, depth: number, z = 0, thickness = 0.15) {
  const v = [V(a[0], a[1], z - depth / 2), V(b[0], b[1], z - depth / 2), V(a[0], a[1], z + depth / 2), V(b[0], b[1], z + depth / 2)];
  topQuad(parent, mat, v[0], v[1], v[2], v[3]);
  const fascia = box(parent, mat, Math.hypot(b[0] - a[0], b[1] - a[1]), thickness, depth - 0.024, (a[0] + b[0]) / 2, (a[1] + b[1]) / 2 - thickness * 0.53, z);
  fascia.rotation.z = Math.atan2(b[1] - a[1], b[0] - a[0]);
}

export function topQuad(parent: T.Object3D, mat: T.Material, a: T.Vector3, b: T.Vector3, c: T.Vector3, d: T.Vector3) {
  const geometry = new T.BufferGeometry();
  geometry.setAttribute('position', new T.Float32BufferAttribute([...a.toArray(), ...b.toArray(), ...c.toArray(), ...d.toArray()], 3));
  geometry.setAttribute('uv', new T.Float32BufferAttribute([0, 1, 1, 1, 0, 0, 1, 0], 2));
  geometry.setIndex([0, 2, 1, 1, 2, 3]);
  geometry.computeVertexNormals();
  return mesh(parent, geometry, mat);
}