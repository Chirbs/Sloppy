using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrchardShift
{
    /// <summary>
    /// Accumulates transformed primitive geometry (quads, boxes, tapered poles,
    /// tori, lathes, ellipsoids) into one static mesh with per-vertex colors —
    /// the Unity counterpart of the three.js geometry merging in farm_html.
    /// Channel 1 (uv2) optionally carries the breeze flex weight.
    /// </summary>
    public sealed class GaMeshBuilder
    {
        private readonly List<Vector3> positions = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<Vector2> uv2s = new List<Vector2>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> indices = new List<int>();
        private bool useUv2;

        public int VertexCount => positions.Count;

        private int Push(Vector3 p, Vector3 n, Vector2 uv, Vector2 uv2, Color tint)
        {
            positions.Add(p);
            normals.Add(n);
            uvs.Add(uv);
            uv2s.Add(uv2);
            colors.Add(tint);
            return positions.Count - 1;
        }

        private static Vector3 FaceNormal(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            return n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;
        }

        /// <summary>Adds a quad given corners in order: bottom-left, bottom-right, top-right, top-left.</summary>
        public int AddQuad(Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl,
            Vector2 uvBl, Vector2 uvBr, Vector2 uvTr, Vector2 uvTl, Color tint)
        {
            Vector3 normal = FaceNormal(bl, br, tl);
            int start = positions.Count;
            Push(bl, normal, uvBl, Vector2.zero, tint);
            Push(br, normal, uvBr, Vector2.zero, tint);
            Push(tr, normal, uvTr, Vector2.zero, tint);
            Push(tl, normal, uvTl, Vector2.zero, tint);
            indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
            indices.Add(start); indices.Add(start + 2); indices.Add(start + 3);
            return start;
        }

        /// <summary>Same as AddQuad but also writes per-vertex uv2 (breeze flex weight in .y).</summary>
        public int AddQuadFlex(Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl,
            Vector2 uvBl, Vector2 uvBr, Vector2 uvTr, Vector2 uvTl,
            Vector2 fBl, Vector2 fBr, Vector2 fTr, Vector2 fTl, Color tint)
        {
            useUv2 = true;
            Vector3 normal = FaceNormal(bl, br, tl);
            int start = positions.Count;
            Push(bl, normal, uvBl, fBl, tint);
            Push(br, normal, uvBr, fBr, tint);
            Push(tr, normal, uvTr, fTr, tint);
            Push(tl, normal, uvTl, fTl, tint);
            indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
            indices.Add(start); indices.Add(start + 2); indices.Add(start + 3);
            return start;
        }

        public int AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC, Color tint)
        {
            Vector3 normal = FaceNormal(a, b, c);
            int start = positions.Count;
            Push(a, normal, uvA, Vector2.zero, tint);
            Push(b, normal, uvB, Vector2.zero, tint);
            Push(c, normal, uvC, Vector2.zero, tint);
            indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
            return start;
        }

        public int AddTriangleFlex(Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC,
            Vector2 fA, Vector2 fB, Vector2 fC, Color tint)
        {
            useUv2 = true;
            Vector3 normal = FaceNormal(a, b, c);
            int start = positions.Count;
            Push(a, normal, uvA, fA, tint);
            Push(b, normal, uvB, fB, tint);
            Push(c, normal, uvC, fC, tint);
            indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
            return start;
        }

        /// <summary>Triangle with per-vertex colors and flex weights (corners a, b, c).</summary>
        public int AddTriangleFlexColors(Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC,
            Vector2 fA, Vector2 fB, Vector2 fC, Color colA, Color colB, Color colC)
        {
            useUv2 = true;
            Vector3 normal = FaceNormal(a, b, c);
            int start = positions.Count;
            Push(a, normal, uvA, fA, colA);
            Push(b, normal, uvB, fB, colB);
            Push(c, normal, uvC, fC, colC);
            indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
            return start;
        }

        /// <summary>Quad (bl, br, tr, tl) with per-vertex colors and flex weights.</summary>
        public int AddQuadFlexColors(Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl,
            Vector2 uvBl, Vector2 uvBr, Vector2 uvTr, Vector2 uvTl,
            Vector2 fBl, Vector2 fBr, Vector2 fTr, Vector2 fTl,
            Color colBl, Color colBr, Color colTr, Color colTl)
        {
            useUv2 = true;
            Vector3 normal = FaceNormal(bl, br, tl);
            int start = positions.Count;
            Push(bl, normal, uvBl, fBl, colBl);
            Push(br, normal, uvBr, fBr, colBr);
            Push(tr, normal, uvTr, fTr, colTr);
            Push(tl, normal, uvTl, fTl, colTl);
            indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
            indices.Add(start); indices.Add(start + 2); indices.Add(start + 3);
            return start;
        }

        /// <summary>Axis-aligned box (no rotation) with plain 0..1 UVs per face.</summary>
        public void AddBox(Vector3 center, Vector3 size, Color tint)
        {
            float x0 = center.x - size.x * 0.5f, x1 = center.x + size.x * 0.5f;
            float y0 = center.y - size.y * 0.5f, y1 = center.y + size.y * 0.5f;
            float z0 = center.z - size.z * 0.5f, z1 = center.z + size.z * 0.5f;
            var uv00 = new Vector2(0f, 0f); var uv10 = new Vector2(1f, 0f);
            var uv11 = new Vector2(1f, 1f); var uv01 = new Vector2(0f, 1f);
            AddQuad(new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), uv00, uv10, uv11, uv01, tint);
            AddQuad(new Vector3(x1, y0, z0), new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), uv00, uv10, uv11, uv01, tint);
            AddQuad(new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x0, y1, z0), uv00, uv10, uv11, uv01, tint);
            AddQuad(new Vector3(x0, y0, z0), new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), uv00, uv10, uv11, uv01, tint);
            AddQuad(new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), new Vector3(x0, y1, z0), uv00, uv10, uv11, uv01, tint);
            AddQuad(new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), uv00, uv10, uv11, uv01, tint);
        }

        /// <summary>Open tapered tube between two points (three.js pole() without caps; radius r1 at a, r2 at b).</summary>
        public void AddPole(Vector3 a, Vector3 b, float r1, float r2, int sides, Color tint)
        {
            Vector3 axis = b - a;
            if (axis.sqrMagnitude < 1e-10f) return;
            Vector3 dir = axis.normalized;
            Vector3 helper = Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 u = Vector3.Cross(dir, helper).normalized;
            Vector3 w = Vector3.Cross(dir, u).normalized;
            int start = positions.Count;
            for (int ring = 0; ring < 2; ring++)
            {
                Vector3 center = ring == 0 ? a : b;
                float radius = ring == 0 ? r1 : r2;
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s / (float)sides * Mathf.PI * 2f;
                    Vector3 offset = (u * Mathf.Cos(angle) + w * Mathf.Sin(angle)) * radius;
                    Push(center + offset, offset.normalized, new Vector2(s / (float)sides, ring), Vector2.zero, tint);
                }
            }
            int stride = sides + 1;
            for (int s = 0; s < sides; s++)
            {
                int i0 = start + s, i1 = start + s + 1, i2 = start + stride + s, i3 = start + stride + s + 1;
                indices.Add(i0); indices.Add(i1); indices.Add(i2);
                indices.Add(i1); indices.Add(i3); indices.Add(i2);
            }
        }

        /// <summary>Capped tapered cylinder along local Y (three.js CylinderGeometry): bottom radius rBottom at -h/2, top rTop at +h/2.</summary>
        public void AddCappedCylinder(Matrix4x4 m, float rBottom, float rTop, float h, int sides, Color tint)
        {
            int start = positions.Count;
            // Side walls with smooth radial normals.
            for (int ring = 0; ring < 2; ring++)
            {
                float y = ring == 0 ? -h * 0.5f : h * 0.5f;
                float r = ring == 0 ? rBottom : rTop;
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    var local = new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                    var nrm = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    Push(m.MultiplyPoint(local), TransformNormal(m, nrm), new Vector2(s / (float)sides, ring), Vector2.zero, tint);
                }
            }
            int stride = sides + 1;
            for (int s = 0; s < sides; s++)
            {
                int i0 = start + s, i1 = start + s + 1, i2 = start + stride + s, i3 = start + stride + s + 1;
                indices.Add(i0); indices.Add(i1); indices.Add(i2);
                indices.Add(i1); indices.Add(i3); indices.Add(i2);
            }
            // Caps (flat fans).
            for (int cap = 0; cap < 2; cap++)
            {
                float y = cap == 0 ? -h * 0.5f : h * 0.5f;
                float r = cap == 0 ? rBottom : rTop;
                var nrm = new Vector3(0f, cap == 0 ? -1f : 1f, 0f);
                int centerIndex = Push(m.MultiplyPoint(new Vector3(0f, y, 0f)), TransformNormal(m, nrm), new Vector2(0.5f, 0.5f), Vector2.zero, tint);
                int ringStart = positions.Count;
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    var local = new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                    Push(m.MultiplyPoint(local), TransformNormal(m, nrm),
                        new Vector2(Mathf.Sin(a) * 0.5f + 0.5f, Mathf.Cos(a) * 0.5f + 0.5f), Vector2.zero, tint);
                }
                for (int s = 0; s < sides; s++)
                {
                    if (cap == 1)
                    {
                        indices.Add(centerIndex); indices.Add(ringStart + s); indices.Add(ringStart + s + 1);
                    }
                    else
                    {
                        indices.Add(centerIndex); indices.Add(ringStart + s + 1); indices.Add(ringStart + s);
                    }
                }
            }
        }

        private static Vector3 TransformNormal(Matrix4x4 m, Vector3 n)
        {
            Vector3 r = m.MultiplyVector(n);
            return r.sqrMagnitude > 1e-12f ? r.normalized : Vector3.up;
        }

        /// <summary>Unit-sphere style ellipsoid (three.js SphereGeometry scaled by the matrix).</summary>
        public void AddEllipsoid(Matrix4x4 m, int lonSegs, int latSegs, Color tint)
        {
            var grid = new Vector3[lonSegs + 1, latSegs + 1];
            var guv = new Vector2[lonSegs + 1, latSegs + 1];
            for (int j = 0; j <= latSegs; j++)
            {
                float theta = j / (float)latSegs * Mathf.PI;
                for (int i = 0; i <= lonSegs; i++)
                {
                    float phi = i / (float)lonSegs * Mathf.PI * 2f;
                    var p = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                    grid[i, j] = m.MultiplyPoint(p);
                    guv[i, j] = new Vector2(i / (float)lonSegs, 1f - j / (float)latSegs);
                }
            }
            for (int j = 0; j < latSegs; j++)
            for (int i = 0; i < lonSegs; i++)
            {
                AddTriangle(grid[i, j], grid[i + 1, j], grid[i, j + 1], guv[i, j], guv[i + 1, j], guv[i, j + 1], tint);
                AddTriangle(grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1], guv[i + 1, j], guv[i + 1, j + 1], guv[i, j + 1], tint);
            }
        }

        /// <summary>Torus in the local XY plane around the Z axis (three.js TorusGeometry).</summary>
        public void AddTorus(Matrix4x4 m, float ringR, float tubeR, int ringSegs, int tubeSegs, Color tint)
        {
            var grid = new Vector3[ringSegs + 1, tubeSegs + 1];
            var guv = new Vector2[ringSegs + 1, tubeSegs + 1];
            for (int j = 0; j <= tubeSegs; j++)
            {
                float psi = j / (float)tubeSegs * Mathf.PI * 2f;
                for (int i = 0; i <= ringSegs; i++)
                {
                    float phi = i / (float)ringSegs * Mathf.PI * 2f;
                    float cx = ringR + tubeR * Mathf.Cos(psi);
                    var p = new Vector3(cx * Mathf.Cos(phi), cx * Mathf.Sin(phi), tubeR * Mathf.Sin(psi));
                    grid[i, j] = m.MultiplyPoint(p);
                    guv[i, j] = new Vector2(i / (float)ringSegs, j / (float)tubeSegs);
                }
            }
            for (int j = 0; j < tubeSegs; j++)
            for (int i = 0; i < ringSegs; i++)
            {
                AddTriangle(grid[i, j], grid[i + 1, j], grid[i, j + 1], guv[i, j], guv[i + 1, j], guv[i, j + 1], tint);
                AddTriangle(grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1], guv[i + 1, j], guv[i + 1, j + 1], guv[i, j + 1], tint);
            }
        }

        /// <summary>Lathe around the local Y axis (three.js LatheGeometry); profile points are (radius, height).</summary>
        public void AddLathe(Matrix4x4 m, Vector2[] profile, int segs, float phiStart, float phiLength, Color tint)
        {
            int rows = profile.Length;
            var grid = new Vector3[segs + 1, rows];
            var guv = new Vector2[segs + 1, rows];
            for (int j = 0; j < rows; j++)
            for (int i = 0; i <= segs; i++)
            {
                float phi = phiStart + i / (float)segs * phiLength;
                var p = new Vector3(profile[j].x * Mathf.Sin(phi), profile[j].y, profile[j].x * Mathf.Cos(phi));
                grid[i, j] = m.MultiplyPoint(p);
                guv[i, j] = new Vector2(i / (float)segs, j / (float)Mathf.Max(1, rows - 1));
            }
            for (int j = 0; j < rows - 1; j++)
            for (int i = 0; i < segs; i++)
            {
                AddTriangle(grid[i, j], grid[i + 1, j], grid[i, j + 1], guv[i, j], guv[i + 1, j], guv[i, j + 1], tint);
                AddTriangle(grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1], guv[i + 1, j], guv[i + 1, j + 1], guv[i, j + 1], tint);
            }
        }

        /// <summary>Flat annulus in the local XZ plane facing +Y (three.js RingGeometry rotated flat).</summary>
        public void AddRingFlat(Matrix4x4 m, float rInner, float rOuter, int segs, Color tint)
        {
            for (int i = 0; i < segs; i++)
            {
                float a0 = i / (float)segs * Mathf.PI * 2f;
                float a1 = (i + 1) / (float)segs * Mathf.PI * 2f;
                Vector3 in0 = m.MultiplyPoint(new Vector3(Mathf.Sin(a0) * rInner, 0f, Mathf.Cos(a0) * rInner));
                Vector3 out0 = m.MultiplyPoint(new Vector3(Mathf.Sin(a0) * rOuter, 0f, Mathf.Cos(a0) * rOuter));
                Vector3 in1 = m.MultiplyPoint(new Vector3(Mathf.Sin(a1) * rInner, 0f, Mathf.Cos(a1) * rInner));
                Vector3 out1 = m.MultiplyPoint(new Vector3(Mathf.Sin(a1) * rOuter, 0f, Mathf.Cos(a1) * rOuter));
                AddTriangle(in0, out0, in1, Vector2.zero, Vector2.zero, Vector2.zero, tint);
                AddTriangle(out0, out1, in1, Vector2.zero, Vector2.zero, Vector2.zero, tint);
            }
        }

        /// <summary>Tube swept along a world-space path (three.js TubeGeometry).</summary>
        public void AddTube(Vector3[] points, float radius, int radialSegs, Color tint)
        {
            int rings = points.Length;
            int start = positions.Count;
            var up = new Vector3(0f, 0f, 1f);
            for (int i = 0; i < rings; i++)
            {
                Vector3 tangent;
                if (i == 0) tangent = points[1] - points[0];
                else if (i == rings - 1) tangent = points[i] - points[i - 1];
                else tangent = points[i + 1] - points[i - 1];
                tangent = tangent.normalized;
                Vector3 reference = Mathf.Abs(tangent.z) > 0.9f ? Vector3.up : up;
                Vector3 n1 = Vector3.Cross(reference, tangent).normalized;
                Vector3 n2 = Vector3.Cross(tangent, n1).normalized;
                for (int s = 0; s <= radialSegs; s++)
                {
                    float a = s / (float)radialSegs * Mathf.PI * 2f;
                    Vector3 offset = (n1 * Mathf.Cos(a) + n2 * Mathf.Sin(a)) * radius;
                    Push(points[i] + offset, offset.normalized, new Vector2(i / (float)Mathf.Max(1, rings - 1), s / (float)radialSegs), Vector2.zero, tint);
                }
            }
            int stride = radialSegs + 1;
            for (int i = 0; i < rings - 1; i++)
            for (int s = 0; s < radialSegs; s++)
            {
                int i0 = start + i * stride + s, i1 = i0 + 1, i2 = i0 + stride, i3 = i2 + 1;
                indices.Add(i0); indices.Add(i2); indices.Add(i1);
                indices.Add(i1); indices.Add(i2); indices.Add(i3);
            }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            if (useUv2) mesh.SetUVs(1, uv2s);
            mesh.SetColors(colors);
            mesh.SetIndices(indices.ToArray(), MeshTopology.Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>GameObject primitive helpers mirroring farm_html/src/farm/mesh.ts.</summary>
    public static class GaGeo
    {
        public static readonly Color White = Color.white;

        public static GameObject Group(Transform parent, string name, float x = 0f, float y = 0f, float z = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            return go;
        }

        private static void StripCollider(GameObject go)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.Destroy(collider);
        }

        public static GameObject MeshObject(Transform parent, Mesh mesh, Material material, float x = 0f, float y = 0f, float z = 0f)
        {
            var go = new GameObject("Mesh");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            if (material != null) renderer.sharedMaterial = material;
            return go;
        }

        /// <summary>Box (three.js box()): size w×h×d centered at x,y,z.</summary>
        public static GameObject Box(Transform parent, Material material, float w, float h, float d, float x, float y, float z)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(w, h, d);
            StripCollider(go);
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>Cylinder (three.js cylinder()): r1 is the TOP radius, r2 the BOTTOM radius.</summary>
        public static GameObject Cylinder(Transform parent, Material material, float r1, float r2, float height, float x, float y, float z, int sides = 12)
        {
            var builder = new GaMeshBuilder();
            builder.AddCappedCylinder(Matrix4x4.identity, r2, r1, height, sides, White);
            return MeshObject(parent, builder.Build("Cylinder"), material, x, y, z);
        }

        public static GameObject Quad(Transform parent, Material material, float w, float h, float x, float y, float z)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(w, h, 1f);
            StripCollider(go);
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>Box stretched between two points (three.js beam()).</summary>
        public static GameObject Beam(Transform parent, Material material, Vector3 a, Vector3 b, float width, float depth = -1f)
        {
            if (depth < 0f) depth = width;
            Vector3 mid = (a + b) * 0.5f;
            var go = Box(parent, material, width, Vector3.Distance(a, b), depth, mid.x, mid.y, mid.z);
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
            return go;
        }

        /// <summary>Tapered cylinder between two points (three.js pole()): radius r1 at a, r2 at b.</summary>
        public static GameObject Pole(Transform parent, Material material, Vector3 a, Vector3 b, float r1, float r2 = -1f, int sides = 8)
        {
            if (r2 < 0f) r2 = r1;
            var builder = new GaMeshBuilder();
            builder.AddCappedCylinder(Matrix4x4.identity, r1, r2, 1f, sides, White);
            Vector3 mid = (a + b) * 0.5f;
            var go = MeshObject(parent, builder.Build("Pole"), material, mid.x, mid.y, mid.z);
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
            go.transform.localScale = new Vector3(1f, Vector3.Distance(a, b), 1f);
            return go;
        }

        /// <summary>Flat quad through four points (three.js topQuad(): a,b,c,d with corner UVs).</summary>
        public static GameObject TopQuad(Transform parent, Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var builder = new GaMeshBuilder();
            builder.AddTriangle(a, c, b, new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(1f, 1f), White);
            builder.AddTriangle(b, c, d, new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f), White);
            return MeshObject(parent, builder.Build("TopQuad"), material);
        }

        /// <summary>Sloped roof panel with fascia board (three.js roofPanel()).</summary>
        public static GameObject RoofPanel(Transform parent, Material material, Vector2 a, Vector2 b, float depth, float zCenter = 0f, float thickness = 0.15f)
        {
            var group = Group(parent, "RoofPanel");
            var v0 = new Vector3(a.x, a.y, zCenter - depth * 0.5f);
            var v1 = new Vector3(b.x, b.y, zCenter - depth * 0.5f);
            var v2 = new Vector3(a.x, a.y, zCenter + depth * 0.5f);
            var v3 = new Vector3(b.x, b.y, zCenter + depth * 0.5f);
            TopQuad(group.transform, material, v0, v1, v2, v3);
            float len = Vector2.Distance(a, b);
            var fascia = Box(group.transform, material, len, thickness, depth - 0.024f,
                (a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f - thickness * 0.53f, zCenter);
            fascia.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            return group;
        }

        /// <summary>
        /// Flat facade from a convex XY profile placed at z (three.js facade()).
        /// An optional convex rectangular hole is cut by half-plane clipping.
        /// UVs are normalized to the profile bounding box, like ShapeGeometry in the prototype.
        /// </summary>
        public static GameObject Facade(Transform parent, Material material, Vector2[] profile, float z, Vector2[] hole = null)
        {
            var builder = new GaMeshBuilder();
            Vector2 min = profile[0], max = profile[0];
            foreach (var p in profile)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            Vector2 size = max - min;
            if (size.x < 1e-5f) size.x = 1f;
            if (size.y < 1e-5f) size.y = 1f;
            Func<Vector2, Vector2> uvOf = p => new Vector2((p.x - min.x) / size.x, (p.y - min.y) / size.y);

            var pieces = new List<List<Vector2>>();
            if (hole == null)
            {
                pieces.Add(new List<Vector2>(profile));
            }
            else
            {
                float hx0 = hole[0].x, hy0 = hole[0].y, hx1 = hole[1].x, hy1 = hole[1].y;
                var basePoly = new List<Vector2>(profile);
                pieces.Add(ClipHalfPlane(basePoly, p => p.x - hx0));                    // x <= hx0
                pieces.Add(ClipHalfPlane(basePoly, p => hx1 - p.x));                    // x >= hx1
                var mid = ClipHalfPlane(ClipHalfPlane(basePoly, p => hx0 - p.x), p => p.x - hx1);
                pieces.Add(ClipHalfPlane(mid, p => p.y - hy0));                         // below hole
                pieces.Add(ClipHalfPlane(mid, p => hy1 - p.y));                         // above hole
            }

            foreach (var poly in pieces)
            {
                if (poly.Count < 3) continue;
                Vector2 centroid = Vector2.zero;
                foreach (var p in poly) centroid += p;
                centroid /= poly.Count;
                for (int i = 0; i < poly.Count; i++)
                {
                    Vector2 pa = poly[i];
                    Vector2 pb = poly[(i + 1) % poly.Count];
                    builder.AddTriangle(
                        new Vector3(centroid.x, centroid.y, z), new Vector3(pa.x, pa.y, z), new Vector3(pb.x, pb.y, z),
                        uvOf(centroid), uvOf(pa), uvOf(pb), White);
                }
            }
            return MeshObject(parent, builder.Build("Facade"), material);
        }

        private static List<Vector2> ClipHalfPlane(List<Vector2> poly, Func<Vector2, float> distance)
        {
            var output = new List<Vector2>();
            if (poly.Count == 0) return output;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 current = poly[i];
                Vector2 previous = poly[(i + poly.Count - 1) % poly.Count];
                float dc = distance(current);
                float dp = distance(previous);
                bool currentIn = dc <= 0f;
                bool previousIn = dp <= 0f;
                if (currentIn != previousIn)
                {
                    float t = dp / (dp - dc);
                    output.Add(previous + (current - previous) * t);
                }
                if (currentIn) output.Add(current);
            }
            return output;
        }

        /// <summary>Extruded profile (front/back caps + side walls), pentagonal gable profiles included.</summary>
        public static GameObject Prism(Transform parent, Material material, Vector2[] profile, float depth, float zCenter = 0f)
        {
            var builder = new GaMeshBuilder();
            int n = profile.Length;
            Vector2 min = profile[0], max = profile[0];
            foreach (var p in profile)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            Vector2 size = max - min;
            if (size.x < 1e-5f) size.x = 1f;
            if (size.y < 1e-5f) size.y = 1f;
            Vector2 centroid = Vector2.zero;
            foreach (var point in profile) centroid += point;
            centroid /= n;
            Func<Vector2, Vector2> uvOf = p => new Vector2((p.x - min.x) / size.x, (p.y - min.y) / size.y);
            for (int i = 0; i < n; i++)
            {
                Vector2 a = profile[i];
                Vector2 b = profile[(i + 1) % n];
                builder.AddTriangle(
                    new Vector3(centroid.x, centroid.y, zCenter + depth * 0.5f),
                    new Vector3(a.x, a.y, zCenter + depth * 0.5f),
                    new Vector3(b.x, b.y, zCenter + depth * 0.5f),
                    uvOf(centroid), uvOf(a), uvOf(b), White);
                builder.AddTriangle(
                    new Vector3(centroid.x, centroid.y, zCenter - depth * 0.5f),
                    new Vector3(b.x, b.y, zCenter - depth * 0.5f),
                    new Vector3(a.x, a.y, zCenter - depth * 0.5f),
                    uvOf(centroid), uvOf(b), uvOf(a), White);
                builder.AddQuad(
                    new Vector3(a.x, a.y, zCenter - depth * 0.5f),
                    new Vector3(b.x, b.y, zCenter - depth * 0.5f),
                    new Vector3(b.x, b.y, zCenter + depth * 0.5f),
                    new Vector3(a.x, a.y, zCenter + depth * 0.5f),
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), White);
            }
            var go = MeshObject(parent, builder.Build("Prism"), material);
            return go;
        }
    }
}
