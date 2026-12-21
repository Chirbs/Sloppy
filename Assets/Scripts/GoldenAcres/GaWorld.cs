using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrchardShift
{
    /// <summary>Textures loaded from Resources (ports of farm_html/public images).</summary>
    public sealed class GaArtTextures
    {
        public Texture2D Valley;
        public Texture2D Canopy;
        public Texture2D Wheat;
        public Texture2D Shadow;

        public static GaArtTextures Load()
        {
            var art = new GaArtTextures
            {
                Valley = Resources.Load<Texture2D>("Textures/ga_valley"),
                Canopy = Resources.Load<Texture2D>("Textures/ga_canopy"),
                Wheat = Resources.Load<Texture2D>("Textures/ga_wheat"),
                Shadow = GaCanvasTextures.ShadowTexture()
            };
            if (art.Valley != null)
            {
                art.Valley.wrapMode = TextureWrapMode.Mirror;
            }
            return art;
        }
    }

    /// <summary>
    /// Terrain, field soil, dirt roads, sky dome and blob shadows —
    /// ports of makeGround / makeSky / softShadow from farm_html/src/farm/art.ts.
    /// </summary>
    public static class GaWorldBuilder
    {
        public const float FogStart = 430f;
        public const float FogEnd = 1800f;
        public static readonly Color FogColor = new Color(0xa9 / 255f, 0xa5 / 255f, 0x8c / 255f, 1f);

        public static Material MakeBreezeMaterial(Texture2D map, Color tint, float alphaClip, float windScale,
            float leanX, float leanY, bool wheatGradient)
        {
            var shader = Shader.Find("Ga/Breeze");
            var material = new Material(shader);
            if (map != null) material.SetTexture("_MainTex", map);
            material.SetColor("_Color", tint);
            material.SetFloat("_AlphaClip", alphaClip);
            material.SetFloat("_WindScale", windScale);
            material.SetFloat("_LeanX", leanX);
            material.SetFloat("_LeanY", leanY);
            material.SetFloat("_WheatGradient", wheatGradient ? 1f : 0f);
            material.SetFloat("_FogStart", FogStart);
            material.SetFloat("_FogEnd", FogEnd);
            material.SetFloat("_FogDensity", 0.01f);
            material.SetColor("_FogColor", FogColor);
            return material;
        }

        public static Material MakeBasicTransparent(Color color, Texture2D map)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var material = new Material(shader) { color = color };
            if (map != null) material.SetTexture("_BaseMap", map);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", 5f);
            material.SetFloat("_DstBlend", 10f);
            material.SetFloat("_ZWrite", 0f);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 3000;
            return material;
        }

        public static Material MakeLitTransparent(Color color, Texture2D map)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = new Material(shader) { color = color };
            if (map != null) material.SetTexture("_BaseMap", map);
            material.SetFloat("_Smoothness", 0.12f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", 5f);
            material.SetFloat("_DstBlend", 10f);
            material.SetFloat("_ZWrite", 0f);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 3000;
            return material;
        }

        private static Material MakeLitGround(Color color, Texture2D map)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = new Material(shader) { color = color };
            if (map != null) material.SetTexture("_BaseMap", map);
            material.SetFloat("_Smoothness", 0.12f);
            return material;
        }

        private static Mesh BuildGrid(int nu, int nv, Func<int, int, Vector3> position,
            Func<int, int, Vector2> uv, Func<int, int, Color> vertexColor, string name)
        {
            int width = nu + 1;
            int height = nv + 1;
            var positions = new Vector3[width * height];
            var uvs = new Vector2[width * height];
            var colors = new Color[width * height];
            for (int iv = 0; iv < height; iv++)
            for (int iu = 0; iu < width; iu++)
            {
                int i = iv * width + iu;
                positions[i] = position(iu, iv);
                uvs[i] = uv(iu, iv);
                colors[i] = vertexColor(iu, iv);
            }
            var indices = new int[nu * nv * 6];
            int k = 0;
            for (int iv = 0; iv < nv; iv++)
            for (int iu = 0; iu < nu; iu++)
            {
                int a = iv * width + iu;
                int b = a + 1;
                int c = a + width;
                int d = c + 1;
                indices[k++] = a; indices[k++] = c; indices[k++] = b;
                indices[k++] = b; indices[k++] = c; indices[k++] = d;
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(positions);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static void BuildGround(Transform parent)
        {
            // Rolling grass terrain (PlaneGeometry 1500×1500, 180 segments,
            // translated by (250, 0, 250) — port of makeGround in art.ts).
            var grassMap = GaCanvasTextures.GroundMap(false);
            var grassMaterial = MakeLitGround(Color.white, grassMap);
            const int segments = 180;
            float step = 1500f / segments;
            var terrain = BuildGrid(segments, segments,
                (iu, iv) =>
                {
                    float x = -500f + iu * step;
                    float z = -500f + iv * step;
                    return new Vector3(x, GaData.TerrainY(x, z) - 0.028f, z);
                },
                (iu, iv) =>
                {
                    float x = -500f + iu * step;
                    float z = -500f + iv * step;
                    return new Vector2(x * 0.22f, z * 0.22f);
                },
                (iu, iv) =>
                {
                    float x = -161f + iu * step;
                    float z = -161f + iv * step;
                    float patch = 0.84f + Mathf.Cos(x * 0.134f + Mathf.Cos(z * 0.173f)) * Mathf.Sin(z * 0.21f + x * 0.07f) * 0.19f;
                    float yard = Mathf.Exp(-(Mathf.Pow((x - 12.8f) / 7f, 2f) + Mathf.Pow((z + 6f) / 4.5f, 2f))) * 0.23f;
                    return new Color(patch + yard, patch - yard * 0.50f, patch - yard * 0.60f, 1f);
                },
                "Terrain");
            var terrainGo = GaGeo.MeshObject(parent, terrain, grassMaterial);
            terrainGo.GetComponent<MeshRenderer>().receiveShadows = true;

            // Distant horizon sheet (6000×6000 at y = -0.11, same offset).
            var horizonMaterial = MakeLitGround(new Color(0xb4 / 255f, 0xbd / 255f, 0x94 / 255f, 1f), grassMap);
            var horizon = BuildGrid(1, 1,
                (iu, iv) => new Vector3(-2750f + iu * 6000f, -0.11f, -2750f + iv * 6000f),
                (iu, iv) => new Vector2((-2750f + iu * 6000f) * 0.22f, (-2750f + iv * 6000f) * 0.22f),
                (iu, iv) => Color.white,
                "Horizon");
            var horizonGo = GaGeo.MeshObject(parent, horizon, horizonMaterial);
            horizonGo.GetComponent<MeshRenderer>().receiveShadows = false;

            // Furrowed field soil following the field's curved left edge (128×128 grid).
            var soilMap = GaCanvasTextures.GroundMap(true);
            var soilMaterial = MakeLitGround(new Color(0xa0 / 255f, 0x7a / 255f, 0x4c / 255f, 1f), soilMap);
            var field = BuildGrid(128, 128,
                (iu, iv) =>
                {
                    float z = GaData.FieldBack + (iv / 128f) * (GaData.FieldFront - GaData.FieldBack);
                    float l = GaData.FieldLeft(z);
                    float x = l + (iu / 128f) * GaData.FieldWidth;
                    float furrow = Mathf.Cos(x * 12.8f + Mathf.Sin(z * 1.6f) * 0.17f);
                    return new Vector3(x, 0.018f + furrow * 0.009f, z);
                },
                (iu, iv) =>
                {
                    float z = GaData.FieldBack + (iv / 128f) * (GaData.FieldFront - GaData.FieldBack);
                    float l = GaData.FieldLeft(z);
                    float x = l + (iu / 128f) * GaData.FieldWidth;
                    return new Vector2(x * 0.52f, z * 0.44f);
                },
                (iu, iv) =>
                {
                    float z = GaData.FieldBack + (iv / 128f) * (GaData.FieldFront - GaData.FieldBack);
                    float l = GaData.FieldLeft(z);
                    float x = l + (iu / 128f) * GaData.FieldWidth;
                    float furrow = Mathf.Cos(x * 12.8f + Mathf.Sin(z * 1.6f) * 0.17f);
                    float a = 0.84f + furrow * 0.19f + Mathf.Sin(x * 0.73f + z * 0.32f) * 0.10f;
                    return new Color(a, a, a, 1f);
                },
                "FieldSoil");
            var fieldGo = GaGeo.MeshObject(parent, field, soilMaterial);
            fieldGo.GetComponent<MeshRenderer>().receiveShadows = true;

            // Dirt roads with twin ruts.
            var trackMap = GaCanvasTextures.TrackMap(soilMap);
            var roadMaterial = MakeLitTransparent(new Color(0xe1 / 255f, 0xcb / 255f, 0xaa / 255f, 1f), trackMap);
            var mainPoints = new System.Collections.Generic.List<Vector3>();
            for (float z = 43f; z > GaData.FieldBack + 0.56f; z -= 1.29f)
            {
                float zz = Mathf.Min(z, GaData.FieldFront);
                mainPoints.Add(new Vector3(GaData.FieldLeft(zz) - 1.95f + Mathf.Max(z - GaData.FieldFront, 0f) * 0.29f, 0f, z));
            }
            mainPoints.Add(new Vector3(-21.15f, 0f, 0.46f));
            mainPoints.Add(new Vector3(-17.5f, 0f, -1.39f));
            mainPoints.Add(new Vector3(-11f, 0f, -1.94f));
            mainPoints.Add(new Vector3(-4f, 0f, -1.74f));
            mainPoints.Add(new Vector3(4f, 0f, -2.06f));
            mainPoints.Add(new Vector3(11.8f, 0f, -2.24f));
            mainPoints.Add(new Vector3(19.7f, 0f, -2.95f));
            mainPoints.Add(new Vector3(27f, 0f, -4.93f));
            mainPoints.Add(new Vector3(41f, 0f, -7.54f));
            PathMesh(parent, roadMaterial, mainPoints.ToArray(), 4.25f);
            PathMesh(parent, roadMaterial, new[]
            {
                new Vector3(19f, 0f, -4.14f), new Vector3(17f, 0f, -7f), new Vector3(16.2f, 0f, -12f),
                new Vector3(18.7f, 0f, -20f), new Vector3(24.8f, 0f, -25.5f), new Vector3(27.6f, 0f, -40f)
            }, 3.3f);
            PathMesh(parent, roadMaterial, new[]
            {
                new Vector3(-14f, 0f, -1.65f), new Vector3(-13.3f, 0f, -6.2f), new Vector3(-12.05f, 0f, -8.6f)
            }, 1.55f);
        }

        private static void PathMesh(Transform parent, Material material, Vector3[] points, float width)
        {
            var curve = new GaCatmullRom(points, false);
            int stations = Mathf.CeilToInt(curve.Length * 2f);
            var builder = new GaMeshBuilder();
            var lefts = new Vector3[stations + 1];
            var rights = new Vector3[stations + 1];
            for (int s = 0; s <= stations; s++)
            {
                float t = s / (float)stations;
                Vector3 at = curve.GetPointAt(t);
                Vector3 tan = curve.GetTangentAt(t);
                float half = width * (0.48f + 0.05f * Mathf.Cos(s * 0.11f));
                for (int e = 0; e < 2; e++)
                {
                    float edge = e == 0 ? -1f : 1f;
                    float x = at.x - tan.z * half * edge;
                    float z = at.z + tan.x * half * edge;
                    var p = new Vector3(x, GaData.TerrainY(x, z) + 0.026f, z);
                    if (e == 0) lefts[s] = p; else rights[s] = p;
                }
            }
            for (int s = 0; s < stations; s++)
            {
                float v0 = s * 0.075f;
                float v1 = (s + 1) * 0.075f;
                builder.AddTriangle(lefts[s], rights[s], lefts[s + 1],
                    new Vector2(0f, v0), new Vector2(1f, v0), new Vector2(0f, v1), Color.white);
                builder.AddTriangle(rights[s], rights[s + 1], lefts[s + 1],
                    new Vector2(1f, v0), new Vector2(1f, v1), new Vector2(0f, v1), Color.white);
            }
            var go = GaGeo.MeshObject(parent, builder.Build("Road"), material);
            go.GetComponent<MeshRenderer>().receiveShadows = true;
        }

        public static GameObject BuildSky(Transform parent, Texture2D valley)
        {
            var shader = Shader.Find("Ga/Sky");
            var material = new Material(shader);
            if (valley != null) material.SetTexture("_Valley", valley);
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Sky";
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(1900f, 1900f, 1900f);
            var collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.Destroy(collider);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            // Layered mountain ranges around the farm (geometry backdrop in
            // place of the valley panorama): a far snowy ring and a nearer
            // forested ring, both hazed by the scene fog.
            BuildRidge(parent, 245f, 255f, 1500f, 40f, 430f, 360,
                new Color(0x51 / 255f, 0x60 / 255f, 0x6e / 255f),
                new Color(0x8b / 255f, 0xa0 / 255f, 0xb4 / 255f),
                new Color(0xf4 / 255f, 0xf7 / 255f, 0xfa / 255f), 1.7f);
            BuildRidge(parent, 245f, 255f, 1050f, 22f, 190f, 300,
                new Color(0x39 / 255f, 0x54 / 255f, 0x3a / 255f),
                new Color(0x5f / 255f, 0x7f / 255f, 0x5e / 255f),
                new Color(0x9d / 255f, 0xb0 / 255f, 0x9a / 255f), 4.2f);
            return go;
        }

        private static Material RidgeMaterial()
        {
            var material = new Material(Shader.Find("Ga/Ridge"));
            material.SetFloat("_FogStart", FogStart);
            material.SetFloat("_FogEnd", FogEnd);
            material.SetColor("_FogColor", FogColor.linear);
            material.SetFloat("_FogAmount", 0.62f);
            return material;
        }

        /// <summary>One ring of mountain silhouette: bottom vertex at y=-6,
        /// crest following layered sine noise, vertex colours grading from
        /// the low colour up to the high (snow) colour by crest fraction.</summary>
        private static GameObject BuildRidge(Transform parent, float cx, float cz, float radius,
            float baseHeight, float peakHeight, int segments,
            Color lowColor, Color midColor, Color highColor, float seed)
        {
            lowColor = lowColor.linear;
            midColor = midColor.linear;
            highColor = highColor.linear;
            var positions = new System.Collections.Generic.List<Vector3>();
            var colors = new System.Collections.Generic.List<Color>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var indices = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float a = t * Mathf.PI * 2f;
                float n = Mathf.Sin(t * 18.85f + seed) * 0.42f
                        + Mathf.Sin(t * 43.98f + seed * 1.7f) * 0.28f
                        + Mathf.Sin(t * 81.68f + seed * 2.9f) * 0.18f
                        + Mathf.Sin(t * 182.2f + seed * 4.3f) * 0.12f;
                float frac = Mathf.Clamp01(0.5f + n);
                float h = baseHeight + (peakHeight - baseHeight) * frac;
                float r = radius * (1f + 0.05f * Mathf.Sin(t * 31.4f + seed * 3.1f));
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                positions.Add(new Vector3(cx + ca * r, -6f, cz + sa * r));
                colors.Add(lowColor);
                uvs.Add(new Vector2(t, 0f));
                positions.Add(new Vector3(cx + ca * r, h, cz + sa * r));
                Color top = frac > 0.55f
                    ? Color.Lerp(midColor, highColor, (frac - 0.55f) / 0.45f)
                    : Color.Lerp(lowColor, midColor, frac / 0.55f);
                colors.Add(top);
                uvs.Add(new Vector2(t, 1f));
            }
            for (int i = 0; i < segments; i++)
            {
                int a0 = i * 2, b0 = a0 + 1, a1 = a0 + 2, b1 = a0 + 3;
                indices.Add(a0); indices.Add(b0); indices.Add(a1);
                indices.Add(b0); indices.Add(b1); indices.Add(a1);
            }
            var mesh = new Mesh { name = "Ridge" };
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetIndices(indices.ToArray(), MeshTopology.Triangles, 0);
            mesh.RecalculateBounds();
            var go = GaGeo.MeshObject(parent, mesh, RidgeMaterial());
            var rend = go.GetComponent<MeshRenderer>();
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            return go;
        }

        /// <summary>Soft radial blob shadow (port of softShadow()).</summary>
        public static GameObject SoftShadow(Transform parent, Texture2D shadowTexture, float x, float z, float w, float d, float opacity)
        {
            var material = MakeBasicTransparent(new Color(0x21 / 255f, 0x1a / 255f, 0x0f / 255f, opacity), shadowTexture);
            material.renderQueue = 2999;
            var go = GaGeo.Quad(parent, material, w, d, x, GaData.TerrainY(x, z) + 0.032f, z);
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var renderer = go.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }
    }
}
