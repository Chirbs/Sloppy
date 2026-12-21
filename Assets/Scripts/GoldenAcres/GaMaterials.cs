using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrchardShift
{
    /// <summary>
    /// Procedural canvas textures ported from farm_html/src/farm/art.ts
    /// (board / roof / window / ground / hay maps drawn pixel by pixel).
    /// </summary>
    public static class GaCanvasTextures
    {
        private static float Hash(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
        }

        private static Color32 ClampColor(float r, float g, float b, float a = 1f)
        {
            return new Color32(
                (byte)Mathf.Clamp(r, 0f, 255f),
                (byte)Mathf.Clamp(g, 0f, 255f),
                (byte)Mathf.Clamp(b, 0f, 255f),
                (byte)Mathf.Clamp(a * 255f, 0f, 255f));
        }

        private static Texture2D Finish(Color32[] pixels, int w, int h, bool repeat)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            tex.colorSpace = TextureColorSpace.sRGB;
            tex.anisotropyLevel = 8;
            if (repeat) tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        private static float GradientAt(float local, float[] stops, float[] values)
        {
            for (int i = 0; i < stops.Length - 1; i++)
            {
                if (local <= stops[i + 1])
                {
                    float t = (local - stops[i]) / Mathf.Max(stops[i + 1] - stops[i], 1e-5f);
                    return Mathf.Lerp(values[i], values[i + 1], Mathf.Clamp01(t));
                }
            }
            return values[values.Length - 1];
        }

        public static Texture2D BoardMap(float[] rgb, int count, bool horizontal, int seed)
        {
            const int size = 512;
            var rng = new GaRandom((uint)seed);
            var tint = new float[count];
            var knotX = new float[count];
            var knotY = new float[count];
            for (int i = 0; i < count; i++)
            {
                tint[i] = ((float)rng.Next() - 0.5f) * 32f;
                knotY[i] = 65f + (float)rng.Next() * 380f;
                knotX[i] = 0.24f + (float)rng.Next() * 0.48f;
            }
            float[] stops = { 0f, 0.07f, 0.25f, 0.88f, 1f };
            float[] offsets = { -14f, 17f, 3f, -2f, -25f };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = horizontal ? y / (float)size : x / (float)size;
                float along = horizontal ? x / (float)size : y / (float)size;
                int board = Mathf.Min(count - 1, Mathf.FloorToInt(u * count));
                float local = u * count - board;
                float shade = tint[board] + GradientAt(local, stops, offsets);
                // Long grain streaks: noise stretched along the board direction.
                float streak = Hash(board * 131 + Mathf.FloorToInt(along * 46f), board * 17 + 3);
                float grain = (streak - 0.5f) * 26f;
                float fine = (Hash(x, y) - 0.5f) * 17f;
                // Knot: elliptical rings around the precomputed centre.
                float knotDist = Mathf.Abs(local - knotX[board]) * 30f;
                float knotAlong = Mathf.Abs(along * 512f - knotY[board]);
                float knot = Mathf.Exp(-(knotDist * knotDist / 30f + knotAlong * knotAlong / 260f)) * -34f;
                float v = shade + grain + fine + knot;
                pixels[y * size + x] = ClampColor(rgb[0] + v, rgb[1] + v * 0.92f, rgb[2] + v * 0.82f);
            }
            return Finish(pixels, size, size, true);
        }

        public static Texture2D RoofMap(int seed)
        {
            const int size = 512;
            const int rows = 24;
            const int cols = 16;
            var rng = new GaRandom((uint)seed);
            var shade = new float[rows, cols + 1];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c <= cols; c++)
                    shade[r, c] = 60f + (float)rng.Next() * 29f;
            var pixels = new Color32[size * size];
            float shingleH = size / (float)rows;
            float shingleW = 32f;
            float[] stops = { 0f, 0.16f, 1f };
            float[] offs = { -13f, 0f, -5f };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int row = Mathf.Min(rows - 1, Mathf.FloorToInt(y / shingleH));
                float localY = (y - row * shingleH) / shingleH;
                float shifted = x + (row % 2 == 0 ? 0f : shingleW * 0.5f);
                int col = Mathf.Abs(Mathf.FloorToInt(shifted / shingleW)) % (cols + 1);
                float v = shade[row, col] + GradientAt(localY, stops, offs) + (Hash(x, y) - 0.5f) * 16f;
                Color32 c = ClampColor(v, v + 2f, v + 6f);
                if (localY > 0.9f) c = ClampColor(v + 30f, v + 28f, v + 22f);
                pixels[y * size + x] = c;
            }
            // The prototype rotates the shingle map by 90° (texture.rotation = PI/2)
            // so the courses stack along the panel slope. Rotate the pixels to match.
            var rotated = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                rotated[y * size + x] = pixels[x * size + (size - 1 - y)];
            return Finish(rotated, size, size, true);
        }

        public static Texture2D WindowMap()
        {
            const int w = 128, h = 192;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = x - 90f;
                float dy = (h - 1 - y) - 137f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy) / 126f;
                float[] stops = { 0f, 0.42f, 0.78f, 1f };
                float[][] cols =
                {
                    new[] { 226f, 182f, 125f }, new[] { 169f, 138f, 105f },
                    new[] { 82f, 82f, 84f }, new[] { 52f, 53f, 55f }
                };
                float r = 0f, g = 0f, b = 0f;
                for (int i = 0; i < stops.Length - 1; i++)
                {
                    if (dist <= stops[i + 1])
                    {
                        float t = Mathf.Clamp01((dist - stops[i]) / Mathf.Max(stops[i + 1] - stops[i], 1e-5f));
                        r = Mathf.Lerp(cols[i][0], cols[i + 1][0], t);
                        g = Mathf.Lerp(cols[i][1], cols[i + 1][1], t);
                        b = Mathf.Lerp(cols[i][2], cols[i + 1][2], t);
                        break;
                    }
                    r = cols[i + 1][0]; g = cols[i + 1][1]; b = cols[i + 1][2];
                }
                // Diagonal glass reflection band.
                float band = (x * 0.24f + (h - y) * 0.76f) / 190f;
                float reflect = Mathf.Exp(-Mathf.Pow((band - 0.42f) / 0.16f, 2f)) * 28f;
                float noise = (Hash(x, y) - 0.5f) * 7f;
                pixels[y * w + x] = ClampColor(r + reflect + noise, g + reflect + noise, b + reflect * 0.9f + noise);
            }
            return Finish(pixels, w, h, false);
        }

        public static Texture2D GroundMap(bool soil)
        {
            const int size = 256;
            var rng = new GaRandom(soil ? 115u : 719u);
            float[] rgb = soil ? new[] { 147f, 110f, 66f } : new[] { 111f, 115f, 64f };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float organic = Mathf.Sin(x * 0.11f + Mathf.Cos(y * 0.08f)) * 6f + Mathf.Sin(y * 0.21f + x * 0.08f) * 5f;
                float value = organic + ((float)rng.Next() - 0.5f) * 45f;
                pixels[y * size + x] = ClampColor(rgb[0] + value, rgb[1] + value, rgb[2] + value);
            }
            for (int i = 0; i < 1100; i++)
            {
                int x = (int)(rng.Next() * size);
                int y = (int)(rng.Next() * size);
                int len = (int)(rng.Next() * (soil ? 4 : 1.4) + 1);
                Color32 c = i % 2 == 0 ? new Color32(32, 24, 15, 255) : new Color32(227, 204, 156, 255);
                for (int k = 0; k <= len && x + k < size; k++) pixels[y * size + x + k] = c;
            }
            return Finish(pixels, size, size, true);
        }

        /// <summary>Road/track strip with twin ruts and soft edges (port of the track canvas).</summary>
        public static Texture2D TrackMap(Texture2D soilCanvasTexture)
        {
            const int w = 256, h = 512;
            var rng = new GaRandom(61u);
            var pixels = new Color32[w * h];
            var soilPixels = soilCanvasTexture != null ? soilCanvasTexture.GetPixels32() : null;
            int soilW = soilCanvasTexture != null ? soilCanvasTexture.width : 0;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color32 baseColor = new Color32(160, 130, 84, 255);
                if (soilPixels != null)
                {
                    int sx = x % soilW;
                    int sy = (y % soilW + soilW) % soilW;
                    baseColor = soilPixels[sy * soilW + sx];
                }
                float edge = Mathf.Min(x, w - 1 - x);
                float rut1 = Mathf.Exp(-Mathf.Pow((x - 70) * 0.039f, 2f));
                float rut2 = Mathf.Exp(-Mathf.Pow((x - 184) * 0.043f, 2f));
                float middle = Mathf.Exp(-Mathf.Pow((x - 126) / 17f, 2f)) * (5f + (float)rng.Next() * 10f);
                float ruts = rut1 + rut2;
                float alpha = Mathf.SmoothStep(3f, 31f, edge + Mathf.Sin(y * 0.19f) * 5f);
                pixels[y * w + x] = ClampColor(
                    baseColor.r + ruts * 11f - middle,
                    baseColor.g + ruts * 8f + middle * 0.10f,
                    baseColor.b + ruts * 7f - middle * 0.28f,
                    alpha);
            }
            var tex = Finish(pixels, w, h, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.wrapModeV = TextureWrapMode.Repeat;
            return tex;
        }

        public static Texture2D HayTexture()
        {
            const int size = 256;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float streak = Hash(x / 2, y / 14);
                float gray = streak * 85f;
                float baseR = 160f, baseG = 118f, baseB = 64f;
                float r = Mathf.Lerp(baseR, 130f + gray, 0.45f);
                float g = Mathf.Lerp(baseG, 86f + gray * 0.87f, 0.45f);
                float b = Mathf.Lerp(baseB, 43f + gray * 0.58f, 0.45f);
                float noise = (Hash(x, y) - 0.5f) * 22f;
                pixels[y * size + x] = ClampColor(r + noise, g + noise, b + noise);
            }
            return Finish(pixels, size, size, true);
        }

        public static Texture2D ShadowTexture()
        {
            const int size = 96;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - 48f, dy = y - 48f;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / 48f);
                float a = Mathf.Pow(1f - d, 1.6f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            return Finish(pixels, size, size, false);
        }
    }

    /// <summary>URP Lit materials matching makeMaterials() in farm_html.</summary>
    public sealed class GaMaterials
    {
        public Material Barn;
        public Material Cream;
        public Material Roof;
        public Material ShedRoof;
        public Material Timber;
        public Material Bark;
        public Material Trim;
        public Material Faded;
        public Material Shutters;
        public Material Stone;
        public Material DarkStone;
        public Material Brick;
        public Material Dark;
        public Material Metal;
        public Material Silo;
        public Material PaleMetal;
        public Material Green;
        public Material GreenDark;
        public Material Tire;
        public Material Tread;
        public Material Yellow;
        public Material Glass;
        public Material WarmGlass;
        public Material Lamp;

        private static Material Lit(Color color, Texture2D map = null, float roughness = 0.88f, float metalness = 0f,
            bool doubleSide = false, Color? emissive = null, Texture2D emissiveMap = null, float emissiveIntensity = 0f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = new Material(shader) { color = color };
            if (map != null) material.SetTexture("_BaseMap", map);
            material.SetFloat("_Smoothness", 1f - roughness);
            material.SetFloat("_Metallic", metalness);
            if (doubleSide && material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Off);
            if (emissive.HasValue)
            {
                material.SetColor("_EmissionColor", emissive.Value * emissiveIntensity);
                if (emissiveMap != null) material.SetTexture("_EmissionMap", emissiveMap);
                material.EnableKeyword("_EMISSION");
            }
            return material;
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;

        public GaMaterials()
        {
            var redMap = GaCanvasTextures.BoardMap(new[] { 139f, 53f, 35f }, 43, false, 9);
            var creamMap = GaCanvasTextures.BoardMap(new[] { 194f, 169f, 119f }, 27, true, 10);
            var logMap = GaCanvasTextures.BoardMap(new[] { 107f, 75f, 43f }, 11, false, 83);
            var steelMap = GaCanvasTextures.BoardMap(new[] { 128f, 129f, 116f }, 56, false, 5);
            var shakes = GaCanvasTextures.RoofMap(70);
            var panes = GaCanvasTextures.WindowMap();

            Barn = Lit(Hex("#ffffff"), redMap, 0.88f, 0f, true);
            Cream = Lit(Hex("#ffffff"), creamMap, 0.88f, 0f, true);
            Roof = Lit(Hex("#f2efeb"), shakes, 0.88f, 0f, true);
            ShedRoof = Lit(Hex("#bb9a70"), shakes, 0.88f, 0f, true);
            Timber = Lit(Hex("#e1c69a"), logMap);
            Bark = Lit(Hex("#a79475"), logMap);
            Trim = Lit(Hex("#e7d8b7"));
            Faded = Lit(Hex("#c3b18c"));
            Shutters = Lit(Hex("#47524a"));
            Stone = Lit(Hex("#827861"));
            DarkStone = Lit(Hex("#5a5143"));
            Brick = Lit(Hex("#885844"));
            Dark = Lit(Hex("#322819"));
            Metal = Lit(Hex("#6e6c62"), null, 0.57f, 0.28f);
            Silo = Lit(Hex("#d3d2c9"), steelMap, 0.56f, 0.28f);
            PaleMetal = Lit(Hex("#bdb7a1"), null, 0.56f, 0.18f, true);
            Green = Lit(Hex("#476438"), null, 0.49f);
            GreenDark = Lit(Hex("#293e2a"));
            Tire = Lit(Hex("#282521"));
            Tread = Lit(Hex("#38342a"));
            Yellow = Lit(Hex("#d8a640"), null, 0.54f);
            Glass = Lit(Hex("#2f3936"), null, 0.35f, 0.27f);
            WarmGlass = Lit(Hex("#b49067"), panes, 0.42f, 0f, false, Hex("#ffa95e"), panes, 0.73f);
            Lamp = Lit(Hex("#ffc16e"), null, 0.88f, 0f, false, Hex("#ff9a35"), null, 1.75f);
        }
    }
}
