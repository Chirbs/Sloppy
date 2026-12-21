using System;
using UnityEngine;

namespace OrchardShift
{
    public sealed class GaHouse
    {
        public GameObject Root;
        public Material Light;
        public Material PorchLamp;
    }

    public sealed class GaBarn
    {
        public GameObject Root;
        public GameObject Left;
        public GameObject Right;
    }

    public sealed class GaWindmill
    {
        public GameObject Root;
        public GameObject Head;
        public GameObject Rotor;
    }

    public sealed class GaShed
    {
        public GameObject Root;
        public Material Light;
    }

    /// <summary>Buildings ported from farm_html/src/farm/structures.ts.</summary>
    public static class GaStructures
    {
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static float Deg(float rad) => rad * Mathf.Rad2Deg;

        public static Material PlainLit(string hex)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = new Material(shader);
            if (ColorUtility.TryParseHtmlString(hex, out Color c)) material.color = c;
            material.SetFloat("_Smoothness", 0.12f);
            return material;
        }

        public static Material PlainLit(string hex, float roughness)
        {
            var material = PlainLit(hex);
            material.SetFloat("_Smoothness", 1f - roughness);
            return material;
        }

        public static void SetEmissive(Material material, Color baseColor, float intensity)
        {
            material.SetColor("_EmissionColor", new Color(baseColor.r * intensity, baseColor.g * intensity, baseColor.b * intensity, 1f));
        }

        private static GameObject WindowAt(Transform parent, GaMaterials m, float x, float y, float z, float w, float h,
            bool shutters = false, Material light = null, float side = 0f)
        {
            var frame = GaGeo.Group(parent, "Window", x, y, z);
            frame.transform.rotation = Quaternion.Euler(0f, Deg(side), 0f);
            var t = frame.transform;
            float th = 0.084f;
            GaGeo.Box(t, m.Dark, w + 0.15f, h + 0.15f, 0.082f, 0f, 0f, 0f);
            GaGeo.Box(t, light != null ? light : m.WarmGlass, w - 0.06f, h - 0.06f, 0.082f, 0f, 0f, 0.049f);
            foreach (float s in new[] { -1f, 1f })
            {
                GaGeo.Box(t, m.Trim, th, h + th, 0.113f, s * w * 0.5f, 0f, 0.063f);
                GaGeo.Box(t, m.Trim, w + th, th, 0.13f, 0f, s * h * 0.5f, 0.064f);
                if (shutters)
                {
                    GaGeo.Box(t, m.Shutters, w * 0.33f, h + 0.09f, 0.11f, s * w * 0.69f, 0f, 0.055f);
                    for (int row = 0; row < 9; row++)
                        GaGeo.Box(t, m.Timber, w * 0.281f, 0.023f, 0.018f, s * w * 0.69f, (row - 4) * h * 0.103f, 0.12f);
                }
            }
            GaGeo.Box(t, m.Trim, 0.039f, h, 0.064f, 0f, 0f, 0.101f);
            GaGeo.Box(t, m.Trim, w, 0.039f, 0.064f, 0f, 0f, 0.101f);
            GaGeo.Box(t, m.Faded, w + 0.20f, 0.084f, 0.21f, 0f, -h * 0.5f - 0.055f, 0.078f);
            return frame;
        }

        private static void Lantern(Transform parent, GaMaterials m, float x, float y, float z, Material glow = null)
        {
            GaGeo.Box(parent, m.Metal, 0.23f, 0.064f, 0.23f, x, y - 0.139f, z);
            GaGeo.Box(parent, glow != null ? glow : m.Lamp, 0.148f, 0.232f, 0.148f, x, y, z);
            var cap = GaGeo.Cylinder(parent, m.Metal, 0.076f, 0.16f, 0.10f, x, y + 0.157f, z, 4);
            cap.transform.rotation = Quaternion.Euler(0f, Deg(Mathf.PI * 0.25f), 0f);
            foreach (float a in new[] { -1f, 1f })
            foreach (float b in new[] { -1f, 1f })
                GaGeo.Box(parent, m.Metal, 0.021f, 0.24f, 0.021f, x + a * 0.085f, y, z + b * 0.085f);
            GaGeo.Beam(parent, m.Metal, V(x, y + 0.213f, z), V(x, y + 0.26f, z - 0.19f), 0.035f);
        }

        private static void Bricks(Transform parent, GaMaterials m, float x, float y, float z, float w, float d, int rows)
        {
            const float h = 0.145f;
            for (int r = 0; r < rows; r++)
            {
                float yy = y + r * h;
                GaGeo.Box(parent, m.DarkStone, w + 0.005f, h - 0.008f, d + 0.006f, x, yy, z);
                for (int k = 0; k < 3; k++)
                {
                    float offset = r % 2 == 0 ? 0.012f : -0.012f;
                    GaGeo.Box(parent, m.Brick, w / 3f - 0.018f, h - 0.025f, d + 0.025f, x + (k - 1) * w / 3f + offset, yy + 0.005f, z);
                }
            }
            GaGeo.Box(parent, m.Stone, w + 0.13f, 0.12f, d + 0.12f, x, y + rows * 0.145f, z);
            GaGeo.Box(parent, m.Dark, w * 0.67f, 0.075f, d * 0.67f, x, y + rows * 0.145f + 0.078f, z);
        }

        private static void Fascia(Transform parent, GaMaterials m, Vector2[] points, float front, float back, float w = 0.10f)
        {
            foreach (float z in new[] { front, back })
            for (int i = 0; i < points.Length - 1; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                GaGeo.Beam(parent, m.Trim, V(a.x, a.y - 0.08f, z), V(b.x, b.y - 0.08f, z), w, 0.145f);
            }
        }

        private static void Foundation(Transform parent, GaMaterials m, float w, float d, float z)
        {
            GaGeo.Box(parent, m.DarkStone, w, 0.36f, d, 0f, 0.19f, z);
            var rng = new GaRandom(401u);
            int count = Mathf.FloorToInt(w * 2.7f);
            for (int i = 0; i < count; i++)
            for (int r = 0; r < 2; r++)
            {
                float x = -w * 0.5f + 0.19f + i * 0.37f + r * 0.13f;
                float sw = 0.31f + (float)rng.Next() * 0.052f;
                float sh = 0.11f + (float)rng.Next() * 0.057f;
                var stone = GaGeo.Box(parent, i % 4 != 0 ? m.Stone : m.DarkStone, sw, sh, 0.12f, x, 0.105f + r * 0.15f, z + d * 0.50f);
                stone.transform.rotation = Quaternion.Euler(0f, 0f, Deg(((float)rng.Next() - 0.5f) * 0.12f));
            }
        }

        public static GaHouse MakeHouse(Transform scene, GaMaterials m)
        {
            var info = GaData.Info(GaLandmark.House);
            var root = GaGeo.Group(scene, "House", info.X, 0f, info.Z);
            root.transform.rotation = Quaternion.Euler(0f, Deg(-0.17f), 0f);
            var fixedGroup = GaGeo.Group(root.transform, "Fixed");
            var fixedT = fixedGroup.transform;
            var light = new Material(m.WarmGlass);
            var porchLamp = new Material(m.Lamp);
            const float w = 8.0f;
            const float d = 6.05f;
            const float eave = 5.0f;
            const float gable = 7.07f;
            Foundation(fixedT, m, w + 0.13f, d + 0.05f, 0f);
            var front = new[]
            {
                new Vector2(-w * 0.5f, 0.35f), new Vector2(w * 0.5f, 0.35f),
                new Vector2(w * 0.5f, eave), new Vector2(0f, gable), new Vector2(-w * 0.5f, eave)
            };
            GaGeo.Facade(fixedT, m.Cream, front, d * 0.5f);
            GaGeo.Facade(fixedT, m.Cream, front, -d * 0.5f);
            foreach (float side in new[] { -1f, 1f })
            {
                GaGeo.Box(fixedT, m.Cream, 0.22f, eave - 0.35f, d, side * (w * 0.5f - 0.105f), (eave + 0.35f) * 0.5f, 0f);
                foreach (float end in new[] { -1f, 1f })
                    GaGeo.Box(fixedT, m.Trim, 0.16f, eave - 0.25f, 0.16f, side * w * 0.5f, eave * 0.5f + 0.11f, end * d * 0.5f);
                foreach (float pos in new[] { -1.47f, 1.5f })
                {
                    WindowAt(fixedT, m, side * (w * 0.5f + 0.026f), 1.60f, pos, 0.76f, 1.12f, false, light, side * Mathf.PI * 0.5f);
                    WindowAt(fixedT, m, side * (w * 0.5f + 0.026f), 4.0f, pos, 0.78f, 1.07f, false, light, side * Mathf.PI * 0.5f);
                }
            }
            var slopes = new[] { new Vector2(-4.37f, 4.94f), new Vector2(0f, 7.23f), new Vector2(4.37f, 4.94f) };
            GaGeo.RoofPanel(fixedT, m.Roof, slopes[0], slopes[1], d + 0.85f);
            GaGeo.RoofPanel(fixedT, m.Roof, slopes[1], slopes[2], d + 0.85f);
            Fascia(fixedT, m, slopes, d * 0.5f + 0.43f, -d * 0.5f - 0.43f, 0.14f);
            GaGeo.Beam(fixedT, m.Metal, V(0f, 7.25f, -3.48f), V(0f, 7.25f, 3.46f), 0.105f);
            Bricks(fixedT, m, 2.16f, 5.62f, -1.42f, 0.66f, 0.78f, 13);

            const float porchDepth = 2.04f;
            float porchZ = d * 0.5f + porchDepth * 0.5f - 0.01f;
            float porchFront = d * 0.5f + porchDepth;
            GaGeo.Box(fixedT, m.Timber, 9.35f, 0.31f, porchDepth, 0.13f, 0.32f, porchZ);
            for (int i = 0; i < 39; i++)
                GaGeo.Box(fixedT, i % 4 != 0 ? m.Timber : m.Faded, 0.224f, 0.061f, porchDepth, -4.46f + i * 0.24f, 0.485f, porchZ);
            const float a = 4.85f;
            const float b = 4.05f;
            GaGeo.TopQuad(fixedT, m.Roof,
                V(-b, 3.22f, d * 0.5f - 0.06f), V(b, 3.22f, d * 0.5f - 0.06f),
                V(-a, 2.77f, porchFront + 0.24f), V(a + 0.15f, 2.77f, porchFront + 0.24f));
            GaGeo.Beam(fixedT, m.Faded, V(-a, 2.69f, porchFront + 0.22f), V(a + 0.15f, 2.69f, porchFront + 0.22f), 0.13f);
            foreach (float side in new[] { -1f, 1f })
                GaGeo.Beam(fixedT, m.Faded, V(side * a, 2.69f, porchFront + 0.22f), V(side * b, 3.16f, d * 0.5f - 0.01f), 0.12f);
            var positions = new[] { -4.45f, -2.85f, -1.18f, 1.2f, 3.02f, 4.56f };
            foreach (float px in positions)
            {
                GaGeo.Box(fixedT, m.Trim, 0.147f, 2.19f, 0.147f, px, 1.59f, porchFront - 0.14f);
                GaGeo.Box(fixedT, m.Faded, 0.23f, 0.16f, 0.23f, px, 0.58f, porchFront - 0.14f);
                GaGeo.Box(fixedT, m.Faded, 0.22f, 0.09f, 0.22f, px, 2.58f, porchFront - 0.14f);
            }
            for (int k = 1; k < positions.Length; k++)
            {
                if (k == 3) continue;
                float from = positions[k - 1];
                float to = positions[k];
                foreach (float ht in new[] { 0.65f, 1.16f })
                    GaGeo.Beam(fixedT, m.Faded, V(from, ht, porchFront - 0.14f), V(to, ht, porchFront - 0.14f), 0.071f, 0.087f);
                for (int i = 1; i < 9; i++)
                    GaGeo.Box(fixedT, m.Trim, 0.036f, 0.48f, 0.044f, Mathf.Lerp(from, to, i / 9f), 0.90f, porchFront - 0.14f);
            }
            for (int i = 0; i < 3; i++)
                GaGeo.Box(fixedT, m.Timber, 1.83f + i * 0.12f, 0.151f, 0.48f + i * 0.34f, 0.04f, 0.417f - i * 0.153f, porchFront + 0.09f);
            GaGeo.Box(fixedT, m.Shutters, 1.18f, 2.10f, 0.12f, 0.02f, 1.55f, d * 0.5f + 0.043f);
            foreach (float side in new[] { -1f, 1f })
                GaGeo.Box(fixedT, m.Trim, 0.10f, 2.14f, 0.17f, 0.02f + side * 0.65f, 1.56f, d * 0.5f + 0.082f);
            GaGeo.Box(fixedT, m.Trim, 1.40f, 0.12f, 0.17f, 0.02f, 2.63f, d * 0.5f + 0.08f);
            GaGeo.Box(fixedT, light, 0.74f, 0.71f, 0.031f, 0.02f, 1.97f, d * 0.5f + 0.12f);
            GaGeo.Box(fixedT, m.Trim, 0.033f, 0.71f, 0.044f, 0.02f, 1.97f, d * 0.5f + 0.15f);
            var knob = GaGeo.Cylinder(fixedT, m.Yellow, 0.044f, 0.048f, 0.055f, 0.44f, 1.46f, d * 0.5f + 0.16f, 8);
            knob.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            foreach (float side in new[] { -1f, 1f })
            {
                WindowAt(fixedT, m, side * 2.33f, 1.60f, d * 0.5f + 0.045f, 0.93f, 1.20f, true, light);
                WindowAt(fixedT, m, side * 1.98f, 4.04f, d * 0.5f + 0.045f, 0.92f, 1.11f, true, light);
                WindowAt(fixedT, m, side * 2.24f, 4.0f, -d * 0.5f - 0.035f, 0.81f, 1.02f, false, light, Mathf.PI);
                WindowAt(fixedT, m, side * 2.07f, 1.62f, -d * 0.5f - 0.035f, 0.83f, 1.19f, false, light, Mathf.PI);
                Lantern(fixedT, m, side * 0.86f, 2.09f, d * 0.5f + 0.25f, porchLamp);
            }
            WindowAt(fixedT, m, 0f, 5.72f, d * 0.5f + 0.045f, 0.70f, 0.95f, false, light);
            GaGeo.Box(fixedT, m.Faded, 2.23f, 0.096f, 0.102f, 0f, 6.37f, d * 0.5f + 0.046f);

            // Side wing with its own lower roof.
            GaGeo.Box(fixedT, m.Cream, 2.09f, 2.34f, 3.93f, 4.80f, 1.45f, -0.62f);
            GaGeo.RoofPanel(fixedT, m.Roof, new Vector2(3.85f, 3.49f), new Vector2(6.05f, 2.63f), 4.39f, -0.62f, 0.17f);
            GaGeo.Beam(fixedT, m.Trim, V(3.85f, 3.41f, 1.60f), V(6.05f, 2.55f, 1.60f), 0.145f);
            WindowAt(fixedT, m, 4.87f, 1.57f, 1.38f, 0.81f, 1.03f, false, light);
            foreach (float xx in new[] { -3.77f, 3.73f })
            {
                GaGeo.Box(fixedT, m.Timber, 1.43f, 0.21f, 0.37f, xx, 0.27f, 5.25f);
                GaGeo.Box(fixedT, m.Dark, 1.34f, 0.03f, 0.28f, xx, 0.393f, 5.25f);
            }
            return new GaHouse { Root = root, Light = light, PorchLamp = porchLamp };
        }

        public static GaBarn MakeBarn(Transform scene, GaMaterials m)
        {
            var info = GaData.Info(GaLandmark.Barn);
            var root = GaGeo.Group(scene, "Barn", info.X, 0f, info.Z);
            root.transform.rotation = Quaternion.Euler(0f, Deg(0.245f), 0f);
            var fixedGroup = GaGeo.Group(root.transform, "Fixed");
            var fixedT = fixedGroup.transform;
            const float d = 8.05f;
            float f = d * 0.5f;
            float back = -d * 0.5f;
            var profile = new[]
            {
                new Vector2(-5.17f, 0.12f), new Vector2(5.17f, 0.12f), new Vector2(5.17f, 4.25f),
                new Vector2(3.48f, 6.57f), new Vector2(0f, 8.19f), new Vector2(-3.48f, 6.57f), new Vector2(-5.17f, 4.25f)
            };
            var hole = new[] { new Vector2(-1.94f, 0.18f), new Vector2(1.94f, 3.40f) };
            GaGeo.Facade(fixedT, m.Barn, profile, f, hole);
            GaGeo.Facade(fixedT, m.Barn, profile, back);
            foreach (float side in new[] { -1f, 1f })
            {
                GaGeo.Box(fixedT, m.Barn, 0.19f, 4.15f, d, side * 5.11f, 2.16f, 0f);
                GaGeo.Box(fixedT, m.Stone, 0.28f, 0.24f, d + 0.17f, side * 5.06f, 0.13f, 0f);
                GaGeo.Box(fixedT, m.Stone, 3.23f, 0.24f, 0.24f, side * 3.56f, 0.13f, f + 0.016f);
                foreach (float face in new[] { back, f })
                    GaGeo.Box(fixedT, m.Trim, 0.174f, 4.16f, 0.21f, side * 5.115f, 2.23f, face + 0.018f);
                foreach (float zz in new[] { -2.14f, 0.04f, 2.31f })
                    WindowAt(fixedT, m, side * 5.23f, 2.24f, zz, 0.76f, 0.82f, false, null, side * Mathf.PI * 0.5f);
                WindowAt(fixedT, m, side * 3.54f, 1.93f, f + 0.07f, 0.70f, 1.00f);
            }
            var roof = new[]
            {
                new Vector2(-5.48f, 4.21f), new Vector2(-3.56f, 6.78f), new Vector2(0f, 8.41f),
                new Vector2(3.56f, 6.78f), new Vector2(5.48f, 4.21f)
            };
            for (int i = 0; i < roof.Length - 1; i++)
                GaGeo.RoofPanel(fixedT, m.Roof, roof[i], roof[i + 1], d + 0.78f, 0f, 0.18f);
            Fascia(fixedT, m, roof, f + 0.39f, back - 0.39f, 0.145f);
            for (int i = 1; i < 4; i++)
                GaGeo.Beam(fixedT, m.Metal, V(roof[i].x, roof[i].y + 0.035f, back - 0.40f), V(roof[i].x, roof[i].y + 0.035f, f + 0.40f), 0.079f);
            foreach (float side in new[] { -1f, 1f })
            {
                GaGeo.Box(fixedT, m.Trim, 0.16f, 3.42f, 0.18f, side * 2.04f, 1.80f, f + 0.095f);
                GaGeo.Box(fixedT, m.Faded, 0.115f, 3.15f, 0.18f, side * 1.90f, 1.77f, f - 0.055f);
                Lantern(fixedT, m, side * 2.45f, 2.69f, f + 0.248f);
            }
            GaGeo.Box(fixedT, m.Trim, 4.30f, 0.178f, 0.205f, 0f, 3.51f, f + 0.092f);
            GaGeo.Box(fixedT, m.Dark, 10.1f, 0.17f, 7.89f, 0f, 0.08f, 0f);
            GaGeo.Box(fixedT, m.Dark, 9.15f, 3.25f, 0.13f, 0f, 1.72f, -2.95f);
            GaGeo.Box(fixedT, m.Timber, 3.80f, 0.13f, 5.41f, 0f, 0.215f, 1.30f);
            foreach (float xx in new[] { -1.71f, 1.71f })
                GaGeo.Beam(fixedT, m.Timber, V(xx, 0.20f, 0.15f), V(xx, 4.1f, 0.15f), 0.178f);
            GaGeo.Box(fixedT, m.Timber, 9.80f, 0.20f, 5.78f, 0f, 3.69f, -0.58f);
            Lantern(fixedT, m, 0.69f, 2.94f, 1.59f);
            for (int i = 0; i < 6; i++)
                GaGeo.Box(fixedT, m.Yellow, 0.85f, 0.46f, 0.57f, (i % 2) * 0.82f - 1.21f, 0.47f + (i / 2) * 0.42f, 0.67f);
            WindowAt(fixedT, m, 0f, 5.16f, f + 0.058f, 2.05f, 1.33f);
            foreach (float side in new[] { -1f, 1f })
            {
                float cx = side * 0.54f;
                foreach (float t in new[] { -1f, 1f })
                    GaGeo.Beam(fixedT, m.Trim, V(cx - 0.46f, 5.17f - t * 0.55f, f + 0.185f), V(cx + 0.46f, 5.17f + t * 0.55f, f + 0.185f), 0.053f);
            }
            WindowAt(fixedT, m, 0f, 6.96f, f + 0.049f, 0.51f, 0.58f);
            GaGeo.Box(fixedT, m.Barn, 1.10f, 0.76f, 1.02f, -0.19f, 8.48f, -0.79f);
            foreach (float side in new[] { -1f, 1f })
            {
                GaGeo.Box(fixedT, m.Dark, 0.18f, 0.48f, 0.61f, -0.19f + side * 0.52f, 8.58f, -0.79f);
                GaGeo.Box(fixedT, m.Dark, 0.65f, 0.48f, 0.10f, -0.19f, 8.58f, -0.79f + side * 0.50f);
                for (int i = 0; i < 4; i++)
                    GaGeo.Box(fixedT, m.Faded, 0.70f, 0.034f, 0.10f, -0.19f, 8.39f + i * 0.112f, -0.79f + side * 0.55f);
            }
            GaGeo.RoofPanel(fixedT, m.Roof, new Vector2(-0.88f, 8.93f), new Vector2(-0.19f, 9.38f), 1.36f, -0.79f);
            GaGeo.RoofPanel(fixedT, m.Roof, new Vector2(-0.19f, 9.38f), new Vector2(0.50f, 8.93f), 1.36f, -0.79f);
            GaGeo.Pole(fixedT, m.Metal, V(-0.20f, 9.30f, -0.79f), V(-0.20f, 9.69f, -0.79f), 0.026f);
            GaGeo.Beam(fixedT, m.Metal, V(-0.20f, 9.63f, -1.14f), V(-0.20f, 9.63f, -0.42f), 0.026f);
            // Lean-to annex on the east side.
            GaGeo.Box(fixedT, m.Barn, 2.71f, 2.77f, 5.05f, 6.41f, 1.49f, -0.43f);
            GaGeo.RoofPanel(fixedT, m.ShedRoof, new Vector2(5.00f, 3.65f), new Vector2(8.01f, 2.86f), 5.50f, -0.43f, 0.16f);
            GaGeo.Beam(fixedT, m.Trim, V(5.00f, 3.57f, 2.32f), V(8.01f, 2.78f, 2.32f), 0.101f);
            WindowAt(fixedT, m, 6.68f, 1.67f, 2.13f, 0.74f, 0.88f);

            GameObject Door(float side)
            {
                var hinge = GaGeo.Group(root.transform, "Door", side * 1.943f, 0.205f, f + 0.166f);
                var ht = hinge.transform;
                const float w = 1.91f;
                const float h = 3.18f;
                float center = -side * w * 0.5f;
                GaGeo.Box(ht, m.Barn, w, h, 0.146f, center, h * 0.5f, 0f);
                foreach (float edge in new[] { -1f, 1f })
                {
                    GaGeo.Box(ht, m.Trim, 0.115f, h, 0.166f, center + edge * (w * 0.5f - 0.055f), h * 0.5f, 0.054f);
                    GaGeo.Box(ht, m.Trim, w, 0.115f, 0.168f, center, h * 0.5f + edge * (h * 0.5f - 0.058f), 0.058f);
                    GaGeo.Beam(ht, m.Trim, V(center - 0.83f, h * 0.5f + edge * 1.46f, 0.135f), V(center + 0.83f, h * 0.5f - edge * 1.46f, 0.135f), 0.102f, 0.063f);
                    GaGeo.Box(ht, m.Metal, 0.28f, 0.07f, 0.056f, -side * 0.18f, h * 0.5f + edge * 1.15f, 0.174f);
                }
                hinge.transform.rotation = Quaternion.Euler(0f, Deg(side * 0.16f), 0f);
                return hinge;
            }

            return new GaBarn { Root = root, Left = Door(-1f), Right = Door(1f) };
        }

        public static GaWindmill MakeWindmill(Transform scene, GaMaterials m)
        {
            var info = GaData.Info(GaLandmark.Windmill);
            var root = GaGeo.Group(scene, "Windmill", info.X, 0f, info.Z);
            root.transform.rotation = Quaternion.Euler(0f, Deg(-0.08f), 0f);
            var baseGroup = GaGeo.Group(root.transform, "Base");
            var bt = baseGroup.transform;
            var levels = new[] { 0.15f, 2.45f, 4.75f, 6.82f, 8.95f, 9.87f };
            Func<float, float> offset = y => Mathf.Lerp(1.38f, 0.27f, y / 9.9f);
            Func<float, Vector3[]> corners = y =>
            {
                float o = offset(y);
                return new[] { V(-o, y, -o), V(o, y, -o), V(o, y, o), V(-o, y, o) };
            };
            var start = corners(levels[0]);
            var end = corners(levels[levels.Length - 1]);
            for (int i = 0; i < 4; i++)
            {
                GaGeo.Beam(bt, m.Timber, start[i], end[i], 0.162f);
                GaGeo.Box(bt, m.Stone, 0.44f, 0.23f, 0.43f, start[i].x, 0.115f, start[i].z);
            }
            for (int k = 0; k < levels.Length - 1; k++)
            {
                var lower = corners(levels[k]);
                var upper = corners(levels[k + 1]);
                for (int side = 0; side < 4; side++)
                {
                    int next = (side + 1) % 4;
                    GaGeo.Beam(bt, m.Metal, lower[side], lower[next], 0.083f);
                    GaGeo.Beam(bt, m.Metal, lower[side], upper[next], 0.069f);
                    GaGeo.Beam(bt, m.Timber, lower[next], upper[side], 0.065f);
                }
            }
            GaGeo.Cylinder(bt, m.Timber, 0.78f, 0.78f, 0.10f, 0f, 7.01f, 0f, 8);
            foreach (float sx in new[] { -1f, 1f })
                GaGeo.Beam(bt, m.Metal, V(sx * 0.16f, 0.24f, 1.23f), V(sx * 0.16f, 8.90f, 0.40f), 0.038f);
            for (int i = 0; i < 27; i++)
                GaGeo.Box(bt, m.Metal, 0.37f, 0.035f, 0.036f, 0f, 0.34f + i * 0.315f, 1.24f - i * 0.03f);
            GaGeo.Cylinder(bt, m.Metal, 0.21f, 0.23f, 0.75f, 0f, 10.05f, 0f, 12);

            var head = GaGeo.Group(root.transform, "Head", 0f, 10.41f, 0f);
            var tail = GaGeo.Group(head.transform, "Tail");
            var tt = tail.transform;
            GaGeo.Pole(tt, m.Metal, V(0f, 0f, 0.67f), V(1.61f, 0.04f, -1.72f), 0.058f);
            GaGeo.Pole(tt, m.Metal, V(0.04f, -0.12f, 0.63f), V(1.90f, -0.32f, -1.98f), 0.036f);
            var vaneProfile = new[]
            {
                new Vector2(1.10f, -0.08f), new Vector2(2.79f, -0.48f),
                new Vector2(2.91f, 0.53f), new Vector2(1.12f, 0.17f)
            };
            var vane = GaGeo.Facade(tt, m.PaleMetal, vaneProfile, -0.63f);
            vane.transform.rotation = Quaternion.Euler(0f, Deg(0.58f), 0f);
            var tailAxle = GaGeo.Cylinder(tt, m.Metal, 0.18f, 0.18f, 0.62f, 0f, 0f, 0.27f, 12);
            tailAxle.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var rotor = GaGeo.Group(head.transform, "Rotor", 0f, 0f, 0.75f);
            var rt = rotor.transform;
            for (int i = 0; i < 18; i++)
            {
                var blade = GaGeo.Group(rt, "Blade");
                blade.transform.rotation = Quaternion.Euler(0f, 0f, Deg(i * Mathf.PI * 2f / 18f));
                var bl = blade.transform;
                var lower = V(-0.115f, 0.68f, -0.022f);
                var upper = V(-0.27f, 2.09f, 0.046f);
                var outP = V(0.245f, 2.06f, 0.13f);
                var inner = V(0.095f, 0.70f, 0.086f);
                GaGeo.TopQuad(bl, i % 5 == 2 ? m.Metal : m.PaleMetal, lower, inner, upper, outP);
                GaGeo.Pole(bl, m.Metal, V(0f, 0.18f, -0.01f), V(-0.015f, 1.83f, 0.074f), 0.022f, 0.019f, 5);
                GaGeo.Pole(bl, m.PaleMetal, upper, outP, 0.021f, 0.021f, 5);
            }
            var ringBuilder = new GaMeshBuilder();
            ringBuilder.AddTorus(Matrix4x4.Translate(new Vector3(0f, 0f, -0.018f)), 1.46f, 0.025f, 72, 5, Color.white);
            GaGeo.MeshObject(rt, ringBuilder.Build("RotorRing"), m.Metal);
            var hub = GaGeo.Cylinder(rt, m.Metal, 0.275f, 0.224f, 0.23f, 0f, 0f, 0.09f, 16);
            hub.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var hubCap = GaGeo.Cylinder(rt, m.Bark, 0.11f, 0.11f, 0.038f, 0f, 0f, 0.23f, 12);
            hubCap.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            return new GaWindmill { Root = root, Head = head, Rotor = rotor };
        }

        public static GameObject MakeSilo(Transform scene, GaMaterials m)
        {
            var info = GaData.Info(GaLandmark.Silo);
            var root = GaGeo.Group(scene, "Silo", info.X, 0f, info.Z);
            var rt = root.transform;
            const float r = 1.48f;
            const float linings = 7.55f;
            GaGeo.Cylinder(rt, m.Stone, 1.53f, 1.66f, 0.27f, 0f, 0.14f, 0f, 32);
            GaGeo.Cylinder(rt, m.Silo, r, r, linings, 0f, linings * 0.5f + 0.22f, 0f, 52);
            for (int j = 0; j < 13; j++)
            {
                float y = 0.31f + j * 0.59f;
                var builder = new GaMeshBuilder();
                var matrix = Matrix4x4.TRS(new Vector3(0f, y, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
                builder.AddTorus(matrix, r + 0.012f, j % 3 != 0 ? 0.026f : 0.044f, 52, 5, Color.white);
                GaGeo.MeshObject(rt, builder.Build("SiloBand"), j % 3 != 0 ? m.Metal : m.PaleMetal);
            }
            float domeY = linings + 0.22f;
            var domeBuilder = new GaMeshBuilder();
            var domeMatrix = Matrix4x4.TRS(new Vector3(0f, domeY, 0f), Quaternion.identity,
                new Vector3(r + 0.07f, (r + 0.07f) * 0.77f, r + 0.07f));
            domeBuilder.AddEllipsoid(domeMatrix, 44, 12, Color.white);
            GaGeo.MeshObject(rt, domeBuilder.Build("SiloDome"), m.PaleMetal);
            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI * 2f / 16f;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 P(float j)
                    {
                        float rr = r + 0.086f;
                        return V(Mathf.Cos(angle) * rr * Mathf.Cos(j), domeY + (r + 0.09f) * 0.77f * Mathf.Sin(j), Mathf.Sin(angle) * rr * Mathf.Cos(j));
                    }
                    GaGeo.Pole(rt, m.Metal, P(k * 0.192f), P((k + 1) * 0.192f), 0.014f, 0.014f, 4);
                }
            }
            GaGeo.Cylinder(rt, m.Metal, 0.23f, 0.25f, 0.11f, 0f, domeY + 1.18f, 0f, 16);
            foreach (float xx in new[] { -0.19f, 0.19f })
                GaGeo.Beam(rt, m.Metal, V(xx + 0.71f, 0.34f, 1.38f), V(xx + 0.71f, 7.93f, 1.38f), 0.054f);
            for (int i = 0; i < 28; i++)
                GaGeo.Box(rt, m.PaleMetal, 0.37f, 0.034f, 0.041f, 0.71f, 0.46f + i * 0.27f, 1.39f);
            GaGeo.Box(rt, m.Metal, 0.63f, 0.95f, 0.11f, -0.30f, 0.85f, 1.45f);
            GaGeo.Box(rt, m.PaleMetal, 0.49f, 0.78f, 0.09f, -0.30f, 0.85f, 1.52f);
            return root;
        }

        public static GaShed MakeShed(Transform scene, GaMaterials m)
        {
            var info = GaData.Info(GaLandmark.Shed);
            var root = GaGeo.Group(scene, "Shed", info.X, 0f, info.Z);
            var rt = root.transform;
            var light = new Material(m.Lamp);
            SetEmissive(light, new Color(1f, 0x9a / 255f, 0x35 / 255f), 0.05f);
            var rafters = new[] { new Vector2(-3.39f, 2.86f), new Vector2(0f, 4.32f), new Vector2(3.39f, 2.86f) };
            GaGeo.RoofPanel(rt, m.ShedRoof, rafters[0], rafters[1], 4.84f, 0f, 0.20f);
            GaGeo.RoofPanel(rt, m.ShedRoof, rafters[1], rafters[2], 4.84f, 0f, 0.20f);
            foreach (float end in new[] { -1f, 1f })
            for (int j = 0; j < 2; j++)
                GaGeo.Beam(rt, m.Timber,
                    V(rafters[j].x, rafters[j].y - 0.13f, end * 2.43f),
                    V(rafters[j + 1].x, rafters[j + 1].y - 0.13f, end * 2.43f), 0.18f);
            foreach (float xx in new[] { -3.03f, 3.03f })
            foreach (float zz in new[] { -2.14f, 2.11f })
            {
                GaGeo.Box(rt, m.Timber, 0.22f, 2.77f, 0.22f, xx, 1.43f, zz);
                GaGeo.Box(rt, m.Stone, 0.33f, 0.23f, 0.32f, xx, 0.117f, zz);
                GaGeo.Beam(rt, m.Timber, V(xx, 2.11f, zz), V(xx * 0.78f, 2.83f, zz), 0.14f);
            }
            GaGeo.Box(rt, m.Timber, 6.23f, 0.25f, 0.195f, 0f, 2.90f, 2.11f);
            GaGeo.Box(rt, m.Barn, 6.21f, 2.61f, 0.15f, 0f, 1.40f, -2.16f);
            GaGeo.Box(rt, m.Timber, 6.31f, 0.08f, 4.46f, 0f, 0.062f, 0f);
            for (int i = 0; i < 5; i++)
            {
                float xx = -2.11f + (i % 3) * 0.9f;
                float yy = i < 3 ? 0.4f : 1.03f;
                GaGeo.Box(rt, m.Timber, 0.80f, 0.61f, 0.68f, xx, yy, -1.46f);
                foreach (float a in new[] { -1f, 1f })
                    GaGeo.Box(rt, m.Faded, 0.085f, 0.62f, 0.055f, xx + 0.32f * a, yy, -1.105f);
            }
            Lantern(rt, m, -2.73f, 2.35f, 2.18f, light);
            return new GaShed { Root = root, Light = light };
        }

        public static void MakeBarnyardDetails(Transform scene, GaMaterials m)
        {
            var root = GaGeo.Group(scene, "BarnyardDetails");
            var rt = root.transform;
            var rng = new GaRandom(32u);
            var crates = new[]
            {
                new Vector2(2.5f, -6.86f), new Vector2(3.42f, -6.92f), new Vector2(12.09f, -6.94f),
                new Vector2(12.74f, -7.13f), new Vector2(-7.8f, -9.6f), new Vector2(22.6f, -7.7f)
            };
            foreach (var c in crates)
            {
                float x = c.x, z = c.y;
                var crate = GaGeo.Group(rt, "Crate", x, 0f, z);
                crate.transform.rotation = Quaternion.Euler(0f, Deg(((float)rng.Next() - 0.5f) * 0.55f), 0f);
                var ct = crate.transform;
                float w = 0.57f + (float)rng.Next() * 0.20f;
                float h = 0.47f + (float)rng.Next() * 0.17f;
                GaGeo.Box(ct, m.Timber, w, h, w, 0f, h * 0.5f, 0f);
                foreach (float side in new[] { -1f, 1f })
                {
                    GaGeo.Box(ct, m.Faded, 0.053f, h + 0.023f, w + 0.042f, side * w * 0.449f, h * 0.5f, 0f);
                    GaGeo.Box(ct, m.Faded, w + 0.025f, 0.043f, 0.054f, 0f, h - 0.026f, side * (w * 0.5f + 0.009f));
                    GaGeo.Beam(ct, m.Faded,
                        V(-w * 0.4f, 0.05f, side * (w * 0.5f + 0.009f)),
                        V(w * 0.4f, h - 0.048f, side * (w * 0.5f + 0.009f)), 0.047f);
                }
            }
            var barrels = new[]
            {
                new Vector2(-16.3f, -6.39f), new Vector2(-9.41f, -7.38f), new Vector2(12.9f, -9.76f),
                new Vector2(20.67f, -8.52f), new Vector2(24.03f, -7.72f)
            };
            foreach (var b in barrels)
            {
                GaGeo.Cylinder(rt, m.Timber, 0.27f, 0.24f, 0.70f, b.x, 0.35f, b.y, 12);
                foreach (float y in new[] { 0.13f, 0.53f })
                    GaGeo.Cylinder(rt, m.Metal, 0.281f, 0.272f, 0.06f, b.x, y, b.y, 12);
            }
            var pottery = PlainLit("#ab613e");
            var pots = new[]
            {
                new Vector2(-17.02f, -6.43f), new Vector2(-8.53f, -6.57f),
                new Vector2(-11.1f, -6.53f), new Vector2(2.19f, -6.74f)
            };
            foreach (var p in pots)
            {
                GaGeo.Cylinder(rt, pottery, 0.195f, 0.135f, 0.27f, p.x, 0.13f, p.y, 12);
                GaGeo.Cylinder(rt, m.Dark, 0.166f, 0.168f, 0.016f, p.x, 0.27f, p.y, 11);
            }
        }
    }
}
