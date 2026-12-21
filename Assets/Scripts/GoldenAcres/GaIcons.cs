using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrchardShift
{
    public enum GaIcon
    {
        Wheat = 0, Sun, Speaker, SpeakerX, Expand, Compress, Camera, Pin,
        Help, Reset, Close, Compass, Check, Target, Map, ChevronRight,
        ArrowUpRight, Move, Pointer, Droplet, House, Barn, Windmill, Silo,
        Tractor, Tree, Boxes, Fence, Cloud, Warehouse, Mouse, Crosshair,
        Count = 32
    }

    /// <summary>
    /// Procedurally drawn line icons (cell-space signed-distance painting),
    /// standing in for the Lucide icons of the web prototype.
    /// </summary>
    public static class GaIcons
    {
        private const int Cell = 64;
        private const int Cols = 8;
        private const int Rows = 4;

        private sealed class Painter
        {
            private readonly List<Func<float, float, float>> strokes = new List<Func<float, float, float>>();
            private readonly List<float> strokeWidths = new List<float>();
            private readonly List<Func<float, float, float>> fills = new List<Func<float, float, float>>();
            private readonly List<Vector2[]> polys = new List<Vector2[]>();

            public void Stroke(Func<float, float, float> distance, float width = 3.2f)
            {
                strokes.Add(distance);
                strokeWidths.Add(width);
            }

            public void Fill(Func<float, float, float> signed)
            {
                fills.Add(signed);
            }

            public void Line(float ax, float ay, float bx, float by, float w = 3.2f)
            {
                Stroke((x, y) => SegDist(x, y, ax, ay, bx, by), w);
            }

            public void CircleStroke(float cx, float cy, float r, float w = 3.2f)
            {
                Stroke((x, y) => Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r), w);
            }

            public void ArcStroke(float cx, float cy, float r, float a0, float a1, float w = 3.2f)
            {
                Stroke((x, y) =>
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float ang = Mathf.Atan2(dy, dx);
                    float span = a1 - a0;
                    float rel = ang - a0;
                    while (rel < 0f) rel += Mathf.PI * 2f;
                    while (rel > Mathf.PI * 2f) rel -= Mathf.PI * 2f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (rel <= span) return Mathf.Abs(dist - r);
                    float e0x = cx + Mathf.Cos(a0) * r, e0y = cy + Mathf.Sin(a0) * r;
                    float e1x = cx + Mathf.Cos(a1) * r, e1y = cy + Mathf.Sin(a1) * r;
                    return Mathf.Min(
                        Mathf.Sqrt((x - e0x) * (x - e0x) + (y - e0y) * (y - e0y)),
                        Mathf.Sqrt((x - e1x) * (x - e1x) + (y - e1y) * (y - e1y)));
                }, w);
            }

            public void Disc(float cx, float cy, float r)
            {
                Fill((x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r);
            }

            public void BoxStroke(float cx, float cy, float hw, float hh, float w = 3.2f)
            {
                Stroke((x, y) => BoxEdgeDist(x, y, cx, cy, hw, hh), w);
            }

            public void PolyFill(params Vector2[] pts)
            {
                polys.Add(pts);
            }

            public float Coverage(float x, float y)
            {
                float best = 0f;
                for (int i = 0; i < strokes.Count; i++)
                {
                    float d = strokes[i](x, y);
                    float half = strokeWidths[i] * 0.5f;
                    float cov = Mathf.Clamp01((half + 0.6f - d) / 1.2f);
                    if (cov > best) best = cov;
                }
                foreach (var f in fills)
                {
                    float cov = Mathf.Clamp01(0.5f - f(x, y));
                    if (cov > best) best = cov;
                }
                foreach (var poly in polys)
                {
                    if (PointInPolygon(x, y, poly))
                    {
                        float edge = PolygonEdgeDist(x, y, poly);
                        float cov = Mathf.Clamp01(0.5f + edge);
                        if (cov > best) best = cov;
                    }
                }
                return best;
            }

            private static float SegDist(float px, float py, float ax, float ay, float bx, float by)
            {
                float dx = bx - ax;
                float dy = by - ay;
                float len2 = dx * dx + dy * dy;
                float t = len2 > 0f ? Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / len2) : 0f;
                float ex = ax + dx * t - px;
                float ey = ay + dy * t - py;
                return Mathf.Sqrt(ex * ex + ey * ey);
            }

            private static float BoxEdgeDist(float x, float y, float cx, float cy, float hw, float hh)
            {
                float qx = Mathf.Abs(x - cx) - hw;
                float qy = Mathf.Abs(y - cy) - hh;
                float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                return Mathf.Abs(outside + inside);
            }

            private static bool PointInPolygon(float x, float y, Vector2[] pts)
            {
                bool inside = false;
                for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                {
                    var a = pts[i];
                    var b = pts[j];
                    if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x)
                        inside = !inside;
                }
                return inside;
            }

            private static float PolygonEdgeDist(float x, float y, Vector2[] pts)
            {
                float best = float.MaxValue;
                for (int i = 0; i < pts.Length; i++)
                {
                    var a = pts[i];
                    var b = pts[(i + 1) % pts.Length];
                    best = Mathf.Min(best, SegDist(x, y, a.x, a.y, b.x, b.y));
                }
                return best;
            }
        }

        public static Sprite[] Generate()
        {
            int w = Cell * Cols;
            int h = Cell * Rows;
            var buffer = new Color32[w * h];
            var sprites = new Sprite[(int)GaIcon.Count];
            for (int icon = 0; icon < (int)GaIcon.Count; icon++)
            {
                var painter = new Painter();
                DrawIcon((GaIcon)icon, painter);
                int ox = (icon % Cols) * Cell;
                int oy = (icon / Cols) * Cell;
                for (int y = 0; y < Cell; y++)
                for (int x = 0; x < Cell; x++)
                {
                    float cov = painter.Coverage(x + 0.5f, y + 0.5f);
                    if (cov <= 0f) continue;
                    buffer[(oy + y) * w + (ox + x)] = new Color32(255, 255, 255, (byte)(cov * 255f));
                }
            }
            // Flip rows (buffer is y-down, textures are y-up).
            var flipped = new Color32[w * h];
            for (int y = 0; y < h; y++)
                Array.Copy(buffer, (h - 1 - y) * w, flipped, y * w, w);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "GaIconAtlas" };
            tex.SetPixels32(flipped);
            tex.Apply(false, false);
            tex.colorSpace = TextureColorSpace.sRGB;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int icon = 0; icon < (int)GaIcon.Count; icon++)
            {
                int col = icon % Cols;
                int row = icon / Cols;
                var rect = new Rect(col * Cell, h - (row + 1) * Cell, Cell, Cell);
                sprites[icon] = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 64f);
            }
            return sprites;
        }

        private static Vector2 P(float x, float y) => new Vector2(x, y);

        private static void SpeakerBody(Painter p)
        {
            p.PolyFill(P(12f, 26f), P(24f, 26f), P(36f, 16f), P(36f, 48f), P(24f, 38f), P(12f, 38f));
        }

        private static void DrawIcon(GaIcon icon, Painter p)
        {
            switch (icon)
            {
                case GaIcon.Wheat:
                {
                    p.Line(32f, 58f, 32f, 12f);
                    for (int i = 0; i < 4; i++)
                    {
                        float y = 24f + i * 8f;
                        p.Line(32f, y + 4f, 21f, y - 6f);
                        p.Line(32f, y + 4f, 43f, y - 6f);
                    }
                    p.Line(32f, 16f, 27f, 6f, 2.2f);
                    p.Line(32f, 16f, 37f, 6f, 2.2f);
                    p.Line(32f, 18f, 32f, 6f, 2.2f);
                    break;
                }
                case GaIcon.Sun:
                {
                    p.CircleStroke(32f, 32f, 9f);
                    p.Disc(32f, 32f, 3f);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI * 0.25f;
                        float ca = Mathf.Cos(a);
                        float sa = Mathf.Sin(a);
                        p.Line(32f + ca * 13.5f, 32f + sa * 13.5f, 32f + ca * 19f, 32f + sa * 19f);
                    }
                    break;
                }
                case GaIcon.Speaker:
                {
                    SpeakerBody(p);
                    p.ArcStroke(36f, 32f, 10f, -0.9f, 0.9f);
                    p.ArcStroke(36f, 32f, 16f, -0.9f, 0.9f);
                    break;
                }
                case GaIcon.SpeakerX:
                {
                    SpeakerBody(p);
                    p.Line(44f, 24f, 54f, 40f);
                    p.Line(54f, 24f, 44f, 40f);
                    break;
                }
                case GaIcon.Expand:
                {
                    p.Line(12f, 24f, 12f, 12f); p.Line(12f, 12f, 24f, 12f);
                    p.Line(40f, 12f, 52f, 12f); p.Line(52f, 12f, 52f, 24f);
                    p.Line(52f, 40f, 52f, 52f); p.Line(52f, 52f, 40f, 52f);
                    p.Line(24f, 52f, 12f, 52f); p.Line(12f, 52f, 12f, 40f);
                    break;
                }
                case GaIcon.Compress:
                {
                    p.Line(12f, 20f, 20f, 20f); p.Line(20f, 20f, 20f, 12f);
                    p.Line(44f, 12f, 44f, 20f); p.Line(44f, 20f, 52f, 20f);
                    p.Line(52f, 44f, 44f, 44f); p.Line(44f, 44f, 44f, 52f);
                    p.Line(20f, 52f, 20f, 44f); p.Line(20f, 44f, 12f, 44f);
                    break;
                }
                case GaIcon.Camera:
                {
                    p.BoxStroke(32f, 35f, 20f, 13f);
                    p.Line(26f, 22f, 30f, 18f); p.Line(30f, 18f, 38f, 18f); p.Line(38f, 18f, 42f, 22f);
                    p.CircleStroke(32f, 35f, 7f);
                    p.Disc(46f, 29f, 1.8f);
                    break;
                }
                case GaIcon.Pin:
                {
                    p.CircleStroke(32f, 24f, 10f);
                    p.Disc(32f, 24f, 3.5f);
                    p.Line(24f, 30f, 32f, 52f);
                    p.Line(40f, 30f, 32f, 52f);
                    break;
                }
                case GaIcon.Help:
                {
                    p.CircleStroke(32f, 32f, 20f);
                    p.ArcStroke(32f, 28f, 7f, Mathf.PI * 1.05f, Mathf.PI * 2.15f);
                    p.Line(39f, 28f, 39f, 36f);
                    p.Disc(32f, 45f, 2.6f);
                    break;
                }
                case GaIcon.Reset:
                {
                    p.ArcStroke(32f, 32f, 17f, -0.6f, Mathf.PI * 1.65f);
                    float ex = 32f + Mathf.Cos(-0.6f) * 17f;
                    float ey = 32f + Mathf.Sin(-0.6f) * 17f;
                    p.Line(ex, ey, ex + 9f, ey + 1f, 3f);
                    p.Line(ex, ey, ex + 2f, ey - 9f, 3f);
                    break;
                }
                case GaIcon.Close:
                {
                    p.Line(20f, 20f, 44f, 44f, 3.6f);
                    p.Line(44f, 20f, 20f, 44f, 3.6f);
                    break;
                }
                case GaIcon.Compass:
                {
                    p.CircleStroke(32f, 32f, 20f);
                    p.PolyFill(P(32f, 15f), P(38f, 32f), P(32f, 32f));
                    p.PolyFill(P(32f, 49f), P(26f, 32f), P(32f, 32f));
                    p.Disc(32f, 32f, 2.4f);
                    break;
                }
                case GaIcon.Check:
                {
                    p.Line(15f, 34f, 28f, 47f, 4f);
                    p.Line(28f, 47f, 49f, 19f, 4f);
                    break;
                }
                case GaIcon.Target:
                {
                    p.CircleStroke(32f, 32f, 18f);
                    p.CircleStroke(32f, 32f, 11f);
                    p.Disc(32f, 32f, 4f);
                    break;
                }
                case GaIcon.Map:
                {
                    var outline = new[] { P(13f, 19f), P(26f, 13f), P(38f, 19f), P(51f, 13f), P(51f, 45f), P(38f, 51f), P(26f, 45f), P(13f, 51f) };
                    for (int i = 0; i < outline.Length; i++)
                    {
                        var a = outline[i];
                        var b = outline[(i + 1) % outline.Length];
                        p.Line(a.x, a.y, b.x, b.y);
                    }
                    p.Line(26f, 13f, 26f, 45f);
                    p.Line(38f, 19f, 38f, 51f);
                    break;
                }
                case GaIcon.ChevronRight:
                {
                    p.Line(24f, 16f, 40f, 32f, 3.6f);
                    p.Line(40f, 32f, 24f, 48f, 3.6f);
                    break;
                }
                case GaIcon.ArrowUpRight:
                {
                    p.Line(18f, 46f, 44f, 20f, 3.4f);
                    p.Line(32f, 20f, 44f, 20f, 3.4f);
                    p.Line(44f, 20f, 44f, 32f, 3.4f);
                    break;
                }
                case GaIcon.Move:
                {
                    p.Disc(32f, 32f, 3f);
                    p.Line(32f, 32f, 32f, 13f);
                    p.Line(32f, 32f, 32f, 51f);
                    p.Line(32f, 32f, 13f, 32f);
                    p.Line(32f, 32f, 51f, 32f);
                    p.Line(27f, 18f, 32f, 12f, 2.8f); p.Line(37f, 18f, 32f, 12f, 2.8f);
                    p.Line(27f, 46f, 32f, 52f, 2.8f); p.Line(37f, 46f, 32f, 52f, 2.8f);
                    p.Line(18f, 27f, 12f, 32f, 2.8f); p.Line(18f, 37f, 12f, 32f, 2.8f);
                    p.Line(46f, 27f, 52f, 32f, 2.8f); p.Line(46f, 37f, 52f, 32f, 2.8f);
                    break;
                }
                case GaIcon.Pointer:
                {
                    p.PolyFill(P(20f, 11f), P(20f, 48f), P(29f, 39f), P(35f, 53f), P(40f, 51f), P(34f, 37f), P(48f, 37f));
                    break;
                }
                case GaIcon.Droplet:
                {
                    p.Fill((x, y) =>
                    {
                        float dCircle = Mathf.Sqrt((x - 32f) * (x - 32f) + (y - 40f) * (y - 40f)) - 12f;
                        float dTri = SignedTri(x, y, P(21f, 42f), P(43f, 42f), P(32f, 13f));
                        return Mathf.Min(dCircle, dTri);
                    });
                    break;
                }
                case GaIcon.House:
                {
                    p.Line(11f, 32f, 32f, 15f);
                    p.Line(32f, 15f, 53f, 32f);
                    p.Line(18f, 28f, 18f, 52f);
                    p.Line(46f, 28f, 46f, 52f);
                    p.Line(18f, 52f, 46f, 52f);
                    p.BoxStroke(32f, 46f, 5.5f, 6f);
                    break;
                }
                case GaIcon.Barn:
                {
                    p.Line(13f, 30f, 24f, 15f);
                    p.Line(24f, 15f, 40f, 15f);
                    p.Line(40f, 15f, 51f, 30f);
                    p.Line(18f, 27f, 18f, 52f);
                    p.Line(46f, 27f, 46f, 52f);
                    p.Line(18f, 52f, 46f, 52f);
                    p.BoxStroke(32f, 45f, 7f, 7f);
                    p.Line(25f, 38f, 39f, 52f, 2.4f);
                    p.Line(39f, 38f, 25f, 52f, 2.4f);
                    break;
                }
                case GaIcon.Windmill:
                {
                    p.CircleStroke(32f, 19f, 13f, 2.4f);
                    p.Line(22f, 9f, 42f, 29f, 2.6f);
                    p.Line(42f, 9f, 22f, 29f, 2.6f);
                    p.Disc(32f, 19f, 3f);
                    p.Line(26f, 54f, 30f, 30f);
                    p.Line(38f, 54f, 34f, 30f);
                    p.Line(27.5f, 46f, 36.5f, 46f, 2.4f);
                    p.Line(28.5f, 38f, 35.5f, 38f, 2.4f);
                    p.Line(34f, 22f, 48f, 28f, 2.4f);
                    break;
                }
                case GaIcon.Silo:
                {
                    p.ArcStroke(32f, 26f, 9f, Mathf.PI, Mathf.PI * 2f);
                    p.Line(23f, 26f, 23f, 53f);
                    p.Line(41f, 26f, 41f, 53f);
                    p.Line(23f, 53f, 41f, 53f);
                    p.Line(23f, 36f, 41f, 36f, 2.4f);
                    p.Line(23f, 45f, 41f, 45f, 2.4f);
                    break;
                }
                case GaIcon.Tractor:
                {
                    p.BoxStroke(21f, 38f, 10f, 6f);
                    p.BoxStroke(41f, 34f, 8f, 12f);
                    p.CircleStroke(20f, 47f, 8f);
                    p.CircleStroke(43f, 44f, 11f);
                    p.Disc(20f, 47f, 2.6f);
                    p.Disc(43f, 44f, 3f);
                    p.Line(24f, 32f, 24f, 24f, 2.6f);
                    break;
                }
                case GaIcon.Tree:
                {
                    p.CircleStroke(23f, 26f, 10f);
                    p.CircleStroke(41f, 26f, 10f);
                    p.CircleStroke(32f, 18f, 11f);
                    p.Line(32f, 34f, 32f, 54f);
                    p.Line(32f, 42f, 24f, 34f, 2.6f);
                    p.Line(32f, 44f, 41f, 37f, 2.6f);
                    break;
                }
                case GaIcon.Boxes:
                {
                    p.BoxStroke(28f, 40f, 15f, 11f);
                    p.Line(13f, 29f, 20f, 20f, 2.6f);
                    p.Line(43f, 29f, 50f, 20f, 2.6f);
                    p.Line(20f, 20f, 50f, 20f, 2.6f);
                    p.Line(50f, 20f, 50f, 40f, 2.6f);
                    p.Line(43f, 40f, 50f, 40f, 2.6f);
                    break;
                }
                case GaIcon.Fence:
                {
                    p.Line(10f, 27f, 54f, 27f);
                    p.Line(10f, 41f, 54f, 41f);
                    foreach (float x in new[] { 17f, 32f, 47f })
                        p.BoxStroke(x, 34f, 3.2f, 15f, 2.8f);
                    break;
                }
                case GaIcon.Cloud:
                {
                    p.Fill((x, y) =>
                    {
                        float d = float.MaxValue;
                        d = Mathf.Min(d, Mathf.Sqrt((x - 23f) * (x - 23f) + (y - 40f) * (y - 40f)) - 9f);
                        d = Mathf.Min(d, Mathf.Sqrt((x - 35f) * (x - 35f) + (y - 33f) * (y - 33f)) - 12f);
                        d = Mathf.Min(d, Mathf.Sqrt((x - 46f) * (x - 46f) + (y - 41f) * (y - 41f)) - 8f);
                        float qx = Mathf.Abs(x - 34f) - 17f;
                        float qy = Mathf.Abs(y - 43f) - 6f;
                        float dBox = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f);
                        return Mathf.Min(d, dBox);
                    });
                    break;
                }
                case GaIcon.Warehouse:
                {
                    p.Line(9f, 30f, 22f, 16f);
                    p.Line(22f, 16f, 42f, 16f);
                    p.Line(42f, 16f, 55f, 30f);
                    p.Line(14f, 27f, 14f, 52f);
                    p.Line(50f, 27f, 50f, 52f);
                    p.Line(14f, 52f, 50f, 52f);
                    p.BoxStroke(32f, 43f, 10f, 9f);
                    p.Line(32f, 34f, 32f, 52f, 2.4f);
                    break;
                }
                case GaIcon.Mouse:
                {
                    p.Stroke((x, y) => BoxEdgeDist(x, y, 32f, 32f, 11f, 20f), 3f);
                    p.Line(32f, 19f, 32f, 28f, 3f);
                    break;
                }
                case GaIcon.Crosshair:
                {
                    p.CircleStroke(32f, 32f, 13f, 2.8f);
                    p.Line(32f, 8f, 32f, 16f, 2.8f);
                    p.Line(32f, 48f, 32f, 56f, 2.8f);
                    p.Line(8f, 32f, 16f, 32f, 2.8f);
                    p.Line(48f, 32f, 56f, 32f, 2.8f);
                    p.Disc(32f, 32f, 2.2f);
                    break;
                }
            }
        }

        private static float BoxEdgeDist(float x, float y, float cx, float cy, float hw, float hh)
        {
            float qx = Mathf.Abs(x - cx) - hw;
            float qy = Mathf.Abs(y - cy) - hh;
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return Mathf.Abs(outside + inside);
        }

        private static float SignedTri(float x, float y, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = EdgeDist(x, y, a, b);
            float d2 = EdgeDist(x, y, b, c);
            float d3 = EdgeDist(x, y, c, a);
            float min = Mathf.Min(d1, Mathf.Min(d2, d3));
            bool inside = (Sign(x, y, a, b) >= 0f) == (Sign(x, y, b, c) >= 0f) && (Sign(x, y, b, c) >= 0f) == (Sign(x, y, c, a) >= 0f);
            return inside ? -min : min;
        }

        private static float Sign(float px, float py, Vector2 a, Vector2 b)
        {
            return (px - b.x) * (a.y - b.y) - (a.x - b.x) * (py - b.y);
        }

        private static float EdgeDist(float px, float py, Vector2 a, Vector2 b)
        {
            float dx = b.x - a.x;
            float dy = b.y - a.y;
            float len2 = dx * dx + dy * dy;
            float t = len2 > 0f ? Mathf.Clamp01(((px - a.x) * dx + (py - a.y) * dy) / len2) : 0f;
            float ex = a.x + dx * t - px;
            float ey = a.y + dy * t - py;
            return Mathf.Sqrt(ex * ex + ey * ey);
        }
    }
}
