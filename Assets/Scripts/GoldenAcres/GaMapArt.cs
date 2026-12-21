using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrchardShift
{
    /// <summary>
    /// Procedural painting of the farm map (port of farm_html/src/FarmMap.tsx):
    /// grass gradient, hills, contour lines, field plots, roads, trees and
    /// building footprints rasterised into textures for the HUD minimap and
    /// the large map dialog. Plot fills live on a separate repaintable layer.
    /// </summary>
    public sealed class GaMapArt
    {
        public Texture2D MapTexture;
        public Texture2D MapCircleTexture;
        public Texture2D PlotTexture;
        public Texture2D PlotCircleTexture;
        public Texture2D ArrowTexture;

        private const int S = 1024;
        private const float K = S / 200f;
        private readonly List<Vector2> outlinePolygon;
        private readonly byte[] plotTiles = new byte[GaData.CropTotal];

        private static Color32 H(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), (byte)(alpha * 255f));
        }

        private static Vector2 Svg(float x, float z) => new Vector2(100f + x * 2.5f, 83f + z * 2.5f);
        private static Vector2 Px(Vector2 svg) => svg * K;

        public GaMapArt()
        {
            outlinePolygon = PlotPolygon(0, 0, 1, 1);

            var baseBuffer = PaintBase();
            MapTexture = ToTexture(baseBuffer, "FarmMap");
            MapCircleTexture = ToTexture(CircleClip(baseBuffer), "FarmMapCircle");
            PaintPlots();
            ArrowTexture = PaintArrow();
            foreach (var tex in new[] { MapTexture, MapCircleTexture, PlotTexture, PlotCircleTexture, ArrowTexture })
            {
                tex.wrapMode = TextureWrapMode.Clamp;
            }
        }

        /// <summary>Replaces the harvested-tile bitmap (256×256 bytes, 0 = standing).</summary>
        public void SetHarvested(byte[] tiles)
        {
            bool changed = false;
            for (int i = 0; i < GaData.CropTotal && i < tiles.Length; i++)
            {
                bool was = plotTiles[i] != 0;
                bool now = tiles[i] != 0;
                if (was != now) { changed = true; plotTiles[i] = tiles[i]; }
            }
            if (changed) PaintPlots();
        }

        private List<Vector2> PlotPolygon(int row, int col, int rows, int cols)
        {
            var pts = new List<Vector2>();
            Vector2 Edge(float t, int side)
            {
                float z = GaData.FieldBack + (GaData.FieldFront - GaData.FieldBack) * ((row + t) / rows);
                float left = GaData.FieldLeft(z);
                return Px(Svg(left + GaData.FieldWidth * ((col + side) / (float)cols), z));
            }
            for (int i = 0; i <= 16; i++) pts.Add(Edge(i / 16f, 0));
            for (int i = 16; i >= 0; i--) pts.Add(Edge(i / 16f, 1));
            return pts;
        }

        // ---------- raster helpers (buffer indexed in svg space, y down) ----------

        private static void Blend(Color32[] buf, int x, int y, Color32 col)
        {
            if (x < 0 || y < 0 || x >= S || y >= S) return;
            int i = y * S + x;
            Color32 dst = buf[i];
            float sa = col.a / 255f;
            float da = dst.a / 255f;
            float outA = sa + da * (1f - sa);
            if (outA <= 0.0001f)
            {
                buf[i] = new Color32(0, 0, 0, 0);
                return;
            }
            float inv = 1f - sa;
            buf[i] = new Color32(
                (byte)((col.r * sa + dst.r * da * inv) / outA),
                (byte)((col.g * sa + dst.g * da * inv) / outA),
                (byte)((col.b * sa + dst.b * da * inv) / outA),
                (byte)(outA * 255f));
        }

        private static void Stamp(Color32[] buf, float cx, float cy, float radius, Color32 col)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radius));
            int x1 = Mathf.Min(S - 1, Mathf.CeilToInt(cx + radius));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radius));
            int y1 = Mathf.Min(S - 1, Mathf.CeilToInt(cy + radius));
            float r2 = radius * radius;
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - cx;
                float dy = y + 0.5f - cy;
                if (dx * dx + dy * dy <= r2) Blend(buf, x, y, col);
            }
        }

        private static void FillPolygon(Color32[] buf, List<Vector2> pts, Color32 col)
        {
            FillPolygonPattern(buf, pts, (x, y) => col);
        }

        private static void FillPolygonPattern(Color32[] buf, List<Vector2> pts, Func<int, int, Color32> paint)
        {
            if (pts.Count < 3) return;
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var p in pts) { minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
            int yStart = Mathf.Max(0, Mathf.FloorToInt(minY));
            int yEnd = Mathf.Min(S - 1, Mathf.CeilToInt(maxY));
            var crossings = new List<float>();
            for (int y = yStart; y <= yEnd; y++)
            {
                float yc = y + 0.5f;
                crossings.Clear();
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector2 a = pts[i];
                    Vector2 b = pts[(i + 1) % pts.Count];
                    if ((a.y <= yc && b.y > yc) || (b.y <= yc && a.y > yc))
                    {
                        float t = (yc - a.y) / (b.y - a.y);
                        crossings.Add(a.x + (b.x - a.x) * t);
                    }
                }
                crossings.Sort();
                for (int i = 0; i + 1 < crossings.Count; i += 2)
                {
                    int x0 = Mathf.Max(0, Mathf.CeilToInt(crossings[i] - 0.5f));
                    int x1 = Mathf.Min(S - 1, Mathf.FloorToInt(crossings[i + 1] - 0.5f));
                    for (int x = x0; x <= x1; x++)
                    {
                        Color32 c = paint(x, y);
                        if (c.a > 0) Blend(buf, x, y, c);
                    }
                }
            }
        }

        private static void StrokePolyline(Color32[] buf, List<Vector2> pts, float widthPx, Color32 col, bool closed = false)
        {
            if (pts.Count < 2) return;
            float radius = widthPx * 0.5f;
            float step = Mathf.Max(0.6f, widthPx * 0.3f);
            int segments = closed ? pts.Count : pts.Count - 1;
            for (int i = 0; i < segments; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % pts.Count];
                float length = Vector2.Distance(a, b);
                int count = Mathf.Max(1, Mathf.CeilToInt(length / step));
                for (int s = 0; s <= count; s++)
                {
                    Vector2 p = Vector2.Lerp(a, b, s / (float)count);
                    Stamp(buf, p.x, p.y, radius, col);
                }
            }
        }

        private static void StrokeDashed(Color32[] buf, List<Vector2> pts, float widthPx, Color32 col, float dashPx, float gapPx)
        {
            float radius = widthPx * 0.5f;
            float travelled = 0f;
            bool on = true;
            float phaseLeft = dashPx;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[i + 1];
                float length = Vector2.Distance(a, b);
                float done = 0f;
                while (done < length)
                {
                    float take = Mathf.Min(phaseLeft, length - done);
                    if (on)
                    {
                        Vector2 p0 = Vector2.Lerp(a, b, done / length);
                        Vector2 p1 = Vector2.Lerp(a, b, (done + take) / length);
                        int steps = Mathf.Max(1, Mathf.CeilToInt(take / 1.2f));
                        for (int s = 0; s <= steps; s++)
                        {
                            Vector2 p = Vector2.Lerp(p0, p1, s / (float)steps);
                            Stamp(buf, p.x, p.y, radius, col);
                        }
                    }
                    done += take;
                    travelled += take;
                    phaseLeft -= take;
                    if (phaseLeft <= 0f)
                    {
                        on = !on;
                        phaseLeft = on ? dashPx : gapPx;
                    }
                }
            }
        }

        private static void FillCircle(Color32[] buf, float cx, float cy, float r, Color32 col)
        {
            Stamp(buf, cx, cy, r, col);
        }

        private static void FillEllipse(Color32[] buf, float cx, float cy, float rx, float ry, Color32 col)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx));
            int x1 = Mathf.Min(S - 1, Mathf.CeilToInt(cx + rx));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - ry));
            int y1 = Mathf.Min(S - 1, Mathf.CeilToInt(cy + ry));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = (x + 0.5f - cx) / rx;
                float dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f) Blend(buf, x, y, col);
            }
        }

        private static List<Vector2> QuadBezier(Vector2 p0, Vector2 p1, Vector2 p2, int n = 20)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float u = 1f - t;
                pts.Add(u * u * p0 + 2f * u * t * p1 + t * t * p2);
            }
            return pts;
        }

        private static List<Vector2> CubicBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, int n = 24)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float u = 1f - t;
                pts.Add(u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3);
            }
            return pts;
        }

        private static Vector2 Reflect(Vector2 control, Vector2 point) => point * 2f - control;

        private static void Append(List<Vector2> target, List<Vector2> segment)
        {
            for (int i = target.Count == 0 ? 0 : 1; i < segment.Count; i++) target.Add(segment[i]);
        }

        private static Texture2D ToTexture(Color32[] svgBuffer, string name)
        {
            var pixels = new Color32[S * S];
            for (int y = 0; y < S; y++)
            {
                int srcY = S - 1 - y;
                Array.Copy(svgBuffer, srcY * S, pixels, y * S, S);
            }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = name };
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static Color32[] CircleClip(Color32[] src)
        {
            var dst = new Color32[S * S];
            float centre = S * 0.5f;
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                int i = y * S + x;
                float dx = x + 0.5f - centre;
                float dy = y + 0.5f - centre;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / (S * 0.5f);
                float a = 1f - Mathf.SmoothStep(0.955f, 1f, d);
                Color32 c = src[i];
                dst[i] = new Color32(c.r, c.g, c.b, (byte)(c.a * a));
            }
            return dst;
        }

        // ---------- base painting ----------

        private Color32[] PaintBase()
        {
            var buf = new Color32[S * S];
            activeBuffer = buf;
            // Diagonal grass gradient #90965e -> #454f32.
            Color32 g0 = H("#90965e");
            Color32 g1 = H("#454f32");
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float t = (x + y) / (2f * S);
                buf[y * S + x] = new Color32(
                    (byte)Mathf.Lerp(g0.r, g1.r, t),
                    (byte)Mathf.Lerp(g0.g, g1.g, t),
                    (byte)Mathf.Lerp(g0.b, g1.b, t), 255);
            }

            // Rolling hills (top shapes).
            var hills1 = new List<Vector2>();
            hills1.Add(Px(new Vector2(0f, 66f)));
            Append(hills1, QuadBezier(Px(new Vector2(0f, 66f)), Px(new Vector2(28f, 65f)), Px(new Vector2(39f, 48f))));
            Append(hills1, QuadBezier(Px(new Vector2(39f, 48f)), Px(Reflect(new Vector2(28f, 65f), new Vector2(39f, 48f))), Px(new Vector2(82f, 43f))));
            Append(hills1, QuadBezier(Px(new Vector2(82f, 43f)), Px(new Vector2(101f, 49f)), Px(new Vector2(112f, 37f))));
            Append(hills1, QuadBezier(Px(new Vector2(112f, 37f)), Px(Reflect(new Vector2(101f, 49f), new Vector2(112f, 37f))), Px(new Vector2(150f, 30f))));
            hills1.Add(Px(new Vector2(200f, 53f)));
            hills1.Add(Px(new Vector2(200f, 0f)));
            hills1.Add(Px(new Vector2(0f, 0f)));
            FillPolygon(buf, hills1, H("#a4a477", 0.27f));

            var hills2 = new List<Vector2>();
            hills2.Add(Px(new Vector2(0f, 111f)));
            Append(hills2, QuadBezier(Px(new Vector2(0f, 111f)), Px(new Vector2(37f, 90f)), Px(new Vector2(60f, 103f))));
            Append(hills2, QuadBezier(Px(new Vector2(60f, 103f)), Px(Reflect(new Vector2(37f, 90f), new Vector2(60f, 103f))), Px(new Vector2(102f, 91f))));
            Append(hills2, QuadBezier(Px(new Vector2(102f, 91f)), Px(new Vector2(128f, 88f)), Px(new Vector2(136f, 47f))));
            Append(hills2, QuadBezier(Px(new Vector2(136f, 47f)), Px(Reflect(new Vector2(128f, 88f), new Vector2(136f, 47f))), Px(new Vector2(200f, 40f))));
            hills2.Add(Px(new Vector2(200f, 0f)));
            hills2.Add(Px(new Vector2(0f, 0f)));
            FillPolygon(buf, hills2, H("#b9b476", 0.18f));

            var hills3 = new List<Vector2>();
            hills3.Add(Px(new Vector2(0f, 161f)));
            Append(hills3, QuadBezier(Px(new Vector2(0f, 161f)), Px(new Vector2(49f, 154f)), Px(new Vector2(82f, 178f))));
            Append(hills3, QuadBezier(Px(new Vector2(82f, 178f)), Px(Reflect(new Vector2(49f, 154f), new Vector2(82f, 178f))), Px(new Vector2(155f, 183f))));
            Append(hills3, QuadBezier(Px(new Vector2(155f, 183f)), Px(Reflect(new Vector2(115f, 202f), new Vector2(155f, 183f))), Px(new Vector2(200f, 162f))));
            hills3.Add(Px(new Vector2(200f, 200f)));
            hills3.Add(Px(new Vector2(0f, 200f)));
            FillPolygon(buf, hills3, H("#303b2b", 0.27f));

            // Contour strokes.
            var contourCol = H("#d9d6a9", 0.39f);
            ContourStrokeChain(new[]
            {
                new Vector2(-9f, 23f), new Vector2(27f, 9f), new Vector2(30f, 32f), new Vector2(63f, 27f),
                new Vector2(84f, 42f), new Vector2(108f, 29f), new Vector2(128f, 13f), new Vector2(162f, 23f),
                new Vector2(185f, 23f), new Vector2(210f, 14f)
            }, contourCol);
            ContourStrokeChain(new[]
            {
                new Vector2(-6f, 29f), new Vector2(28f, 18f), new Vector2(35f, 39f), new Vector2(64f, 32f),
                new Vector2(85f, 47f), new Vector2(110f, 34f), new Vector2(129f, 20f), new Vector2(159f, 30f),
                new Vector2(189f, 31f), new Vector2(212f, 21f)
            }, contourCol);
            ContourStrokeChain(new[]
            {
                new Vector2(-2f, 36f), new Vector2(21f, 26f), new Vector2(41f, 44f), new Vector2(64f, 39f),
                new Vector2(84f, 51f), new Vector2(110f, 43f), new Vector2(132f, 26f), new Vector2(158f, 37f),
                new Vector2(189f, 36f), new Vector2(210f, 27f)
            }, contourCol);
            // Bottom contours (three quadratic subpaths).
            ContourQuadChain(new[] { new Vector2(-10f, 164f), new Vector2(34f, 157f), new Vector2(68f, 167f), new Vector2(133f, 183f), new Vector2(194f, 165f), new Vector2(220f, 170f) }, contourCol);
            ContourQuadChain(new[] { new Vector2(-9f, 170f), new Vector2(32f, 162f), new Vector2(68f, 174f), new Vector2(133f, 190f), new Vector2(194f, 172f), new Vector2(220f, 175f) }, contourCol);
            ContourQuadChain(new[] { new Vector2(-7f, 177f), new Vector2(32f, 168f), new Vector2(68f, 181f), new Vector2(133f, 197f), new Vector2(194f, 179f), new Vector2(220f, 182f) }, contourCol);

            // Paper grain sprinkles.
            var paperRng = new GaRandom(12u);
            for (int i = 0; i < 900; i++)
            {
                int x = Mathf.FloorToInt((float)paperRng.Next() * S);
                int y = Mathf.FloorToInt((float)paperRng.Next() * S);
                Blend(buf, x, y, i % 2 == 0 ? H("#f1e2ae", 0.10f) : H("#313b24", 0.09f));
                Blend(buf, x + 2, y + 1, i % 2 == 0 ? H("#f1e2ae", 0.10f) : H("#313b24", 0.09f));
            }

            // Field outline fill + stroke (segment fills are on their own layer).
            FillPolygon(buf, outlinePolygon, H("#b18b47"));
            StrokePolyline(buf, outlinePolygon, 2.3f * K, H("#816642"), true);

            // Roads.
            PaintRoads(buf);

            // Trees.
            PaintTrees(buf);

            // Buildings.
            PaintBuildings(buf);

            // Soft edge vignette.
            float centre = S * 0.5f;
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = x + 0.5f - centre;
                float dy = y + 0.5f - centre;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / (S * 0.5f);
                float a = 0.32f * Mathf.SmoothStep(0.52f, 1f, d);
                if (a > 0.001f) Blend(buf, x, y, H("#181c15", a));
            }
            return buf;
        }

        private void ContourStrokeChain(Vector2[] points, Color32 col)
        {
            // points: start, c1, c2, end, c2', end', c2'', end'' ... cubic with smooth reflections.
            StrokeChainOn(points, col);
        }

        private Color32[] activeBuffer;

        private void StrokeChainOn(Vector2[] points, Color32 col)
        {
            var pts = new List<Vector2> { Px(points[0]) };
            Vector2 prevControl2 = points[2];
            Vector2 current = points[3];
            Append(pts, CubicBezier(Px(points[0]), Px(points[1]), Px(points[2]), Px(current)));
            for (int i = 4; i + 1 < points.Length; i += 2)
            {
                Vector2 c2 = points[i];
                Vector2 end = points[i + 1];
                Vector2 reflected = Reflect(prevControl2, current);
                Append(pts, CubicBezier(Px(current), Px(reflected), Px(c2), Px(end)));
                prevControl2 = c2;
                current = end;
            }
            // Rasterise onto the buffer currently being painted (stored by PaintBase).
            if (activeBuffer != null) StrokePolyline(activeBuffer, pts, 0.65f * K, col);
        }

        private void ContourQuadChain(Vector2[] points, Color32 col)
        {
            var pts = new List<Vector2> { Px(points[0]) };
            Vector2 prevControl = points[1];
            Vector2 current = points[2];
            Append(pts, QuadBezier(Px(points[0]), Px(points[1]), Px(current)));
            for (int i = 3; i < points.Length; i++)
            {
                Vector2 end = points[i];
                Vector2 reflected = Reflect(prevControl, current);
                Append(pts, QuadBezier(Px(current), Px(reflected), Px(end)));
                prevControl = reflected;
                current = end;
            }
            if (activeBuffer != null) StrokePolyline(activeBuffer, pts, 0.65f * K, col);
        }

        private void PaintRoads(Color32[] buf)
        {
            var main = new List<Vector2>();
            main.Add(Px(Svg(15.8f, 42f)));
            for (int i = 0; i < 24; i++)
            {
                float z = 34f - i * 1.36f;
                main.Add(Px(Svg(GaData.FieldLeft(Mathf.Min(z, GaData.FieldFront)) - 1.92f, z)));
            }
            Vector2 last = Svg(GaData.FieldLeft(Mathf.Min(34f - 23 * 1.36f, GaData.FieldFront)) - 1.92f, 34f - 23 * 1.36f);
            Append(main, QuadBezier(Px(last), Px(Svg(-24f, -1.65f)), Px(Svg(-15.6f, -1.56f)), 24));
            Append(main, CubicBezier(Px(Svg(-15.6f, -1.56f)), Px(Svg(-2f, -2.00f)), Px(Svg(14f, -1.93f)), Px(Svg(29f, -5.8f)), 32));
            main.Add(Px(Svg(44f, -8.4f)));

            var branches = new List<List<Vector2>>();
            var b1 = new List<Vector2> { Px(Svg(-16f, -4.3f)) };
            Append(b1, QuadBezier(Px(Svg(-16f, -4.3f)), Px(Svg(-13.3f, -5.3f)), Px(Svg(-12.8f, -13.5f)), 20));
            branches.Add(b1);
            var b2 = new List<Vector2> { Px(Svg(20f, -4.6f)) };
            Append(b2, CubicBezier(Px(Svg(20f, -4.6f)), Px(Svg(15.5f, -10.4f)), Px(Svg(18f, -20f)), Px(Svg(25.5f, -23.6f)), 28));
            b2.Add(Px(Svg(27.3f, -41.2f)));
            branches.Add(b2);
            var b3 = new List<Vector2> { Px(Svg(-32.3f, -15.1f)) };
            Append(b3, QuadBezier(Px(Svg(-32.3f, -15.1f)), Px(Svg(-22.3f, -24f)), Px(Svg(-13.6f, -24.65f)), 20));
            branches.Add(b3);

            StrokePolyline(buf, main, 10f * K, H("#655d39", 0.36f));
            StrokePolyline(buf, main, 7.2f * K, H("#baa474"));
            foreach (var b in branches) StrokePolyline(buf, b, 4.1f * K, H("#ad9969"));
            StrokeDashed(buf, main, 0.8f * K, H("#d2bb8b", 0.65f), 3f * K, 2f * K);
        }

        private void PaintTrees(Color32[] buf)
        {
            var orchard = GaData.Info(GaLandmark.Orchard);
            var trees = new List<Vector3>
            {
                new Vector3(orchard.X, orchard.Z, 5.7f),
                new Vector3(-23.8f, -5.4f, 6.4f), new Vector3(-21.4f, -15.3f, 5.4f),
                new Vector3(-16.9f, -19.1f, 4.5f), new Vector3(-8.7f, -17.5f, 4.7f),
                new Vector3(0.7f, -19.3f, 6.1f), new Vector3(4.8f, -18.6f, 5.3f),
                new Vector3(17.9f, -17.9f, 5.1f), new Vector3(27.2f, -9.4f, 5.5f),
                new Vector3(31f, 0f, 5.5f)
            };
            var rng = new GaRandom(3356u);
            for (int k = 0; k < 86; k++)
            {
                float x = -40f + (float)rng.Next() * 78f;
                float z = -36f + (float)rng.Next() * 83f;
                bool inField = z > GaData.FieldBack - 2.3f && x > GaData.FieldLeft(Mathf.Min(z, GaData.FieldFront)) - 6.4f && x < GaData.FieldRight(Mathf.Clamp(z, GaData.FieldBack, GaData.FieldFront)) + 3.1f;
                bool inYard = x > -19.45f && x < 22.0f && z > -19.6f && z < 1.1f;
                if (inField || inYard) continue;
                trees.Add(new Vector3(x, z, 1.4f + (float)rng.Next() * 3.4f));
            }
            for (int i = 0; i < trees.Count; i++)
            {
                var t = trees[i];
                Vector2 c = Px(Svg(t.x, t.y));
                float size = t.z * K;
                FillEllipse(buf, c.x + 1.6f * K, c.y + 1.9f * K, size, size * 0.67f, H("#293522", 0.59f));
                FillCircle(buf, c.x, c.y, size * 1.06f, H("#3e4c32"));
                FillCircle(buf, c.x, c.y, size, i % 3 != 0 ? H("#53623b") : H("#677047"));
                FillCircle(buf, c.x - size * 0.2f, c.y - size * 0.27f, size * 0.62f, H(i % 2 != 0 ? "#7c8450" : "#8b8d55", 0.74f));
            }
        }

        private void PaintBuildings(Color32[] buf)
        {
            // House footprint (rotated -5°).
            var house = GaData.Info(GaLandmark.House);
            var hc = Px(Svg(house.X, house.Z));
            RotatedGroup(buf, hc, -5f, g =>
            {
                g.Rect(-10.6f, -7.2f, 24.3f, 18.6f, H("#514832", 0.57f), null, 0f);
                g.Rect(-10.6f, -8.7f, 22.4f, 17.8f, H("#d3bd8e"), H("#776a4b"), 0.87f);
                g.PolyFill(new[] { new Vector2(-10.6f, -8.6f), new Vector2(0.85f, -8.6f), new Vector2(0.85f, 6.5f), new Vector2(-10.6f, 6.5f) }, H("#ada27c"));
                g.Line(new Vector2(0.85f, -8.6f), new Vector2(0.85f, 7.8f), 0.75f, H("#f0d9a1"));
                g.Line(new Vector2(-10.5f, 6.6f), new Vector2(11.5f, 6.6f), 0.75f, H("#f0d9a1"));
            });
            // Barn footprint (rotated +5°).
            var barn = GaData.Info(GaLandmark.Barn);
            var bc = Px(Svg(barn.X, barn.Z));
            RotatedGroup(buf, bc, 5f, g =>
            {
                g.Rect(-12.7f, -9.4f, 29.7f, 20.6f, H("#493d2a", 0.57f), null, 0f);
                g.Rect(-13.1f, -10.1f, 26.2f, 19.4f, H("#a26048"), H("#624631"), 1f);
                g.PolyFill(new[] { new Vector2(0f, -9.7f), new Vector2(12.6f, -9.7f), new Vector2(12.6f, 8.8f), new Vector2(0f, 8.8f) }, H("#7d4b3c"));
                g.Line(new Vector2(0f, -9.9f), new Vector2(0f, 9.1f), 1f, H("#d8976c"));
                g.Line(new Vector2(-4.4f, 8.7f), new Vector2(4.4f, 8.7f), 1f, H("#dfc89c"));
            });
            // Silo + windmill circles.
            var silo = GaData.Info(GaLandmark.Silo);
            var sc = Px(Svg(silo.X, silo.Z));
            FillCircle(buf, sc.x, sc.y, 4.2f * K * 1.1f, H("#686752"));
            FillCircle(buf, sc.x, sc.y, 4.2f * K, H("#a4a391"));
            var windmill = GaData.Info(GaLandmark.Windmill);
            var wc = Px(Svg(windmill.X, windmill.Z));
            FillCircle(buf, wc.x, wc.y, 3.15f * K * 1.12f, H("#554a34"));
            FillCircle(buf, wc.x, wc.y, 3.15f * K, H("#b9ad91"));
            // Shed rectangle.
            var shed = GaData.Info(GaLandmark.Shed);
            var shc = Px(Svg(shed.X, shed.Z));
            RectAt(buf, shc.x - 7.6f * K, shc.y - 4.9f * K, 15.4f * K, 10.3f * K, H("#866449"), H("#67523a"), 0.75f * K);
            // Hay bale + tractor.
            var hay = GaData.Info(GaLandmark.Hay);
            var hayc = Px(Svg(hay.X, hay.Z));
            FillCircle(buf, hayc.x, hayc.y, 2.1f * K, H("#d4a263"));
            var tractor = GaData.Info(GaLandmark.Tractor);
            var tc = Px(Svg(tractor.X, tractor.Z));
            RectAt(buf, tc.x - 3.7f * K, tc.y - 1.7f * K, 7.4f * K, 3.4f * K, H("#4d623d"), null, 0f);
        }

        private static void RectAt(Color32[] buf, float x, float y, float w, float h, Color32 fill, Color32? stroke, float strokeW)
        {
            var pts = new List<Vector2> { new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h) };
            FillPolygon(buf, pts, fill);
            if (stroke.HasValue) StrokePolyline(buf, pts, strokeW, stroke.Value, true);
        }

        private sealed class RotGroup
        {
            private readonly Color32[] buf;
            private readonly Vector2 centre;
            private readonly float cos;
            private readonly float sin;

            public RotGroup(Color32[] buffer, Vector2 centrePx, float angleDeg)
            {
                buf = buffer;
                centre = centrePx;
                float a = angleDeg * Mathf.Deg2Rad;
                cos = Mathf.Cos(a);
                sin = Mathf.Sin(a);
            }

            private Vector2 T(Vector2 localSvg)
            {
                var p = localSvg * K;
                return new Vector2(centre.x + p.x * cos - p.y * sin, centre.y + p.x * sin + p.y * cos);
            }

            public void Rect(float x, float y, float w, float h, Color32 fill, Color32? stroke, float strokeSvgW)
            {
                var pts = new List<Vector2>
                {
                    T(new Vector2(x, y)), T(new Vector2(x + w, y)),
                    T(new Vector2(x + w, y + h)), T(new Vector2(x, y + h))
                };
                FillPolygon(buf, pts, fill);
                if (stroke.HasValue) StrokePolyline(buf, pts, strokeSvgW * K, stroke.Value, true);
            }

            public void PolyFill(Vector2[] localPts, Color32 fill)
            {
                var pts = new List<Vector2>();
                foreach (var p in localPts) pts.Add(T(p));
                FillPolygon(buf, pts, fill);
            }

            public void Line(Vector2 a, Vector2 b, float widthSvg, Color32 col)
            {
                StrokePolyline(buf, new List<Vector2> { T(a), T(b) }, widthSvg * K, col);
            }
        }

        private static void RotatedGroup(Color32[] buf, Vector2 centrePx, float angleDeg, Action<RotGroup> draw)
        {
            draw(new RotGroup(buf, centrePx, angleDeg));
        }

        // ---------- plot layer ----------

        private void PaintPlots()
        {
            var buf = new Color32[S * S];
            // Only tiles inside the painted canvas area are drawn (the field is
            // 512 m deep; the local map canvas covers roughly x ∈ [-44, 44],
            // z ∈ [-37, 51]).
            for (int row = 0; row < GaData.CropRows; row++)
            for (int col = 0; col < GaData.CropColumns; col++)
            {
                int i = row * GaData.CropColumns + col;
                Vector2 center = GaData.CropCenter(i);
                if (center.x < -46f || center.x > 46f || center.y < -39f || center.y > 53f) continue;
                var polygon = PlotPolygon(row, col, GaData.CropRows, GaData.CropColumns);
                Color32 fill = plotTiles[i] != 0 ? H("#806344") : (i % 3 == 1 ? H("#ca9d54") : H("#c39a52"));
                FillPolygon(buf, polygon, fill);
                StrokePolyline(buf, polygon, 0.35f * K, H("#8e713e"), true);
            }
            // Furrow striping over the whole outline, rotated -4 degrees.
            float ang = -4f * Mathf.Deg2Rad;
            float cosA = Mathf.Cos(ang);
            float sinA = Mathf.Sin(ang);
            float period = 4.4f * K;
            FillPolygonPattern(buf, outlinePolygon, (x, y) =>
            {
                float u = x * cosA - y * sinA;
                float phase = u / period;
                float frac = phase - Mathf.Floor(phase);
                if (frac > 0.10f && frac < 0.30f) return H("#644727", 0.30f);
                if (frac > 0.40f && frac < 0.47f) return H("#f2d48e", 0.30f);
                return new Color32(0, 0, 0, 0);
            });
            if (PlotTexture != null) UnityEngine.Object.Destroy(PlotTexture);
            if (PlotCircleTexture != null) UnityEngine.Object.Destroy(PlotCircleTexture);
            PlotTexture = ToTexture(buf, "FarmPlots");
            PlotCircleTexture = ToTexture(CircleClip(buf), "FarmPlotsCircle");
        }

        private static Texture2D PaintArrow()
        {
            const int size = 256;
            var buf = new Color32[size * size];
            float scale = 4f;
            Vector2 C(float x, float y) => new Vector2(size * 0.5f + x * scale, size * 0.5f + y * scale);
            // View cone (soft triangle).
            var cone = new List<Vector2> { C(0f, -22f), C(-12f, -5f), C(12f, -5f) };
            var coneCurve = QuadBezier(C(-12f, -5f), C(0f, 2f), C(12f, -5f), 12);
            cone.AddRange(coneCurve.GetRange(1, coneCurve.Count - 2));
            // Halo.
            float haloR = 10.2f * scale;
            // Fill cone via scanline on the small buffer.
            FillPolygonSmall(buf, size, cone, H("#ffdf88", 0.22f));
            // Halo + arrow body.
            StampSmall(buf, size, size * 0.5f, size * 0.5f, haloR, H("#f5d58d", 0.24f));
            var arrow = new List<Vector2> { C(0f, -9.6f), C(6.45f, 6.6f), C(0f, 3.9f), C(-6.45f, 6.6f) };
            FillPolygonSmall(buf, size, arrow, H("#ffda7b"));
            StrokePolylineSmall(buf, size, arrow, 1.65f * scale * 0.9f, H("#473915"), true);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "MapArrow" };
            var flipped = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                int srcY = size - 1 - y;
                Array.Copy(buf, srcY * size, flipped, y * size, size);
            }
            tex.SetPixels32(flipped);
            tex.Apply(false, false);
            return tex;
        }

        private static void BlendSmall(Color32[] buf, int size, int x, int y, Color32 col)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return;
            int i = y * size + x;
            Color32 dst = buf[i];
            float sa = col.a / 255f;
            float da = dst.a / 255f;
            float outA = sa + da * (1f - sa);
            if (outA <= 0.0001f) { buf[i] = new Color32(0, 0, 0, 0); return; }
            float inv = 1f - sa;
            buf[i] = new Color32(
                (byte)((col.r * sa + dst.r * da * inv) / outA),
                (byte)((col.g * sa + dst.g * da * inv) / outA),
                (byte)((col.b * sa + dst.b * da * inv) / outA),
                (byte)(outA * 255f));
        }

        private static void StampSmall(Color32[] buf, int size, float cx, float cy, float radius, Color32 col)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radius));
            int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(cx + radius));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radius));
            int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(cy + radius));
            float r2 = radius * radius;
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - cx;
                float dy = y + 0.5f - cy;
                if (dx * dx + dy * dy <= r2) BlendSmall(buf, size, x, y, col);
            }
        }

        private static void FillPolygonSmall(Color32[] buf, int size, List<Vector2> pts, Color32 col)
        {
            var crossings = new List<float>();
            for (int y = 0; y < size; y++)
            {
                float yc = y + 0.5f;
                crossings.Clear();
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector2 a = pts[i];
                    Vector2 b = pts[(i + 1) % pts.Count];
                    if ((a.y <= yc && b.y > yc) || (b.y <= yc && a.y > yc))
                    {
                        float t = (yc - a.y) / (b.y - a.y);
                        crossings.Add(a.x + (b.x - a.x) * t);
                    }
                }
                crossings.Sort();
                for (int i = 0; i + 1 < crossings.Count; i += 2)
                {
                    int x0 = Mathf.Max(0, Mathf.CeilToInt(crossings[i] - 0.5f));
                    int x1 = Mathf.Min(size - 1, Mathf.FloorToInt(crossings[i + 1] - 0.5f));
                    for (int x = x0; x <= x1; x++) BlendSmall(buf, size, x, y, col);
                }
            }
        }

        private static void StrokePolylineSmall(Color32[] buf, int size, List<Vector2> pts, float widthPx, Color32 col, bool closed)
        {
            float radius = widthPx * 0.5f;
            int segments = closed ? pts.Count : pts.Count - 1;
            for (int i = 0; i < segments; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % pts.Count];
                float length = Vector2.Distance(a, b);
                int count = Mathf.Max(1, Mathf.CeilToInt(length / Mathf.Max(0.6f, widthPx * 0.3f)));
                for (int s = 0; s <= count; s++)
                {
                    Vector2 p = Vector2.Lerp(a, b, s / (float)count);
                    StampSmall(buf, size, p.x, p.y, radius, col);
                }
            }
        }
    }
}
