using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrchardShift
{
    /// <summary>
    /// The streamed wheat field: 4,194,304 procedural ears on a 512×512 m field,
    /// rendered as a cache of merged-geometry chunks (two LODs) plus a canopy
    /// sheet — a Unity port of farm_html/src/farm/field.ts.
    ///
    /// Harvesting is per-ear by hand: aiming at a ripe 2×2 m tile and pressing
    /// E (or holding it) pulls its 64 ears out one by one — each stalk bends
    /// toward the hand, lifts and collapses to stubble via a CPU vertex
    /// animation on the LOD0 chunk mesh. When the last ear of the tile is out,
    /// its bit flips in the shared 256×256 harvest bitmap (sampled by the
    /// wheat/canopy shaders) and the tile persists as cut.
    /// </summary>
    public sealed class GaField
    {
        private const float NearDist = 40f;
        private const float FarDist = 86f;
        private const int ChunkBudget = 92;
        private const int CacheSize = ChunkBudget + 20;
        private const int PlantsPerChunkSide = 32; // 8 m chunk / 0.25 m spacing
        private const int TilesPerChunkSide = 4;   // 8 m chunk / 2 m tile
        /// <summary>Seconds per ear pull animation (upgrade-tunable).</summary>
        public float PullDurationSeconds = 0.55f;
        /// <summary>Delay between consecutive ears in a tile pull.</summary>
        public float PullStaggerSeconds = 0.045f;
        /// <summary>Max distance for aiming at a ripe tile.</summary>
        public float PullReachMeters = 3.4f;
        /// <summary>Fallback search radius for a free tile near the player.</summary>
        public float PullFallbackMeters = 2.2f;
        private const float FlexTop = 1.6603f; // pow(1.36, 1.65)

        private static readonly uint[] Palette =
        {
            0xffeac4u, 0xf6c981u, 0xffda9cu, 0xd9ad63u, 0xffe7b4u, 0xd0a465u, 0xffeaccu
        };

        public byte[] Tiles { get; private set; }
        public int HarvestedTiles { get; private set; }
        public int HarvestedEars { get; private set; }

        public Action<Vector3> OnEarStart;
        public Action<Vector3> OnEarPulled;
        public Action<int> OnTileComplete;

        public bool IsPulling => currentTile >= 0;
        /// <summary>Progress of the lead ear in the active pull (0..1).</summary>
        public float PullProgress01 { get; private set; }
        public Vector3 PullPoint { get; private set; }

        private Transform root;
        private Material wheatMaterial;
        private Material canopyMaterial;
        private Texture2D harvestTex;
        private readonly List<ChunkSlot> slots = new List<ChunkSlot>();
        private readonly Dictionary<int, ChunkSlot> byChunk = new Dictionary<int, ChunkSlot>();
        private readonly List<VisibleChunk> visible = new List<VisibleChunk>();
        private bool firstSentinel = true;
        private bool firstLoad = true;
        private bool lastTravel;
        private Vector3 lastCamera;
        private Vector3 lastDirection;
        private float lastUpdate = -10f;
        private float streamTime;
        private int revision;

        private int currentTile = -1;
        private int earsRemaining;
        private readonly List<EarPull> pulls = new List<EarPull>();
        private readonly List<ChunkSlot> dirtySlots = new List<ChunkSlot>();

        // Build scratch buffers (reused across chunk builds).
        private readonly List<Vector3> sPos = new List<Vector3>(17000);
        private readonly List<Vector2> sUv = new List<Vector2>(17000);
        private readonly List<Vector2> sUv2 = new List<Vector2>(17000);
        private readonly List<Color> sCol = new List<Color>(17000);
        private readonly List<Vector3> sNorm = new List<Vector3>(17000);
        private readonly List<int> sIdx = new List<int>(37000);
        private readonly List<float> sFlexN = new List<float>(17000);
        private readonly List<float> sH01 = new List<float>(17000);

        private sealed class ChunkSlot
        {
            public GameObject Go;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public int ChunkId = -1;
            public int Lod = -1;
            public int Touched;
            public bool Visible;
            public int PullRefs;
            public Vector3[] BasePositions;
            public Vector3[] CurrentPositions;
            public float[] FlexN;
            public float[] H01;
        }

        private struct VisibleChunk
        {
            public int Id;
            public int Lod;
            public float Distance;
        }

        private sealed class EarPull
        {
            public ChunkSlot Slot;
            public int VertexStart;
            public int VertexCount;
            public Vector2 Dir;
            public Vector3 HeadPoint;
            public float Delay;
            public float Age;
            public bool Started;
            public bool Done;
        }

        private static Color HexColor(uint hex)
        {
            return new Color(
                ((hex >> 16) & 0xFF) / 255f,
                ((hex >> 8) & 0xFF) / 255f,
                (hex & 0xFF) / 255f, 1f);
        }

        private static float Smooth01(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        public static GaField Build(Transform parent, Texture2D wheatTexture, byte[] restoredTiles = null)
        {
            var field = new GaField();
            var rootGo = new GameObject("Wheat field — 4,194,304 ears (streamed)");
            rootGo.transform.SetParent(parent, false);
            field.root = rootGo.transform;

            field.Tiles = new byte[GaData.CropTotal];
            if (restoredTiles != null && restoredTiles.Length == GaData.CropTotal)
            {
                Array.Copy(restoredTiles, field.Tiles, GaData.CropTotal);
                for (int i = 0; i < field.Tiles.Length; i++)
                    if (field.Tiles[i] != 0) field.HarvestedTiles++;
            }
            field.HarvestedEars = field.HarvestedTiles * GaData.StalksPerTile;

            field.harvestTex = new Texture2D(GaData.CropColumns, GaData.CropRows, TextureFormat.R8, false)
            {
                name = "HarvestBitmap",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
            field.RefreshHarvestTexture();

            field.wheatMaterial = GaWorldBuilder.MakeBreezeMaterial(
                wheatTexture, Color.white, 0.27f, 0.118f, 0.095f, -0.025f, true);
            field.wheatMaterial.SetTexture("_HarvestTex", field.harvestTex);
            field.wheatMaterial.SetFloat("_HarvestEnabled", 1f);

            field.BuildCanopy();

            for (int i = 0; i < CacheSize; i++)
            {
                var go = new GameObject("WheatChunk");
                go.transform.SetParent(field.root, false);
                var filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = new Mesh { name = "WheatChunkMesh" };
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = field.wheatMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
                field.slots.Add(new ChunkSlot
                {
                    Go = go,
                    Filter = filter,
                    Renderer = renderer
                });
            }
            return field;
        }

        private void BuildCanopy()
        {
            var canopyShader = Shader.Find("Ga/Canopy");
            canopyMaterial = new Material(canopyShader);
            canopyMaterial.SetTexture("_MainTex", MakeCoverTexture());
            canopyMaterial.SetTexture("_HarvestTex", harvestTex);
            canopyMaterial.SetColor("_Color", HexColor(0xf3d492u));
            canopyMaterial.SetFloat("_NearFade", 49f);
            canopyMaterial.SetFloat("_FarFade", 82f);
            canopyMaterial.SetFloat("_FogStart", GaWorldBuilder.FogStart);
            canopyMaterial.SetFloat("_FogEnd", GaWorldBuilder.FogEnd);
            canopyMaterial.SetFloat("_FogDensity", 0.01f);
            canopyMaterial.SetColor("_FogColor", GaWorldBuilder.FogColor);

            const int segs = 96;
            var positions = new List<Vector3>((segs + 1) * (segs + 1));
            var uvs = new List<Vector2>((segs + 1) * (segs + 1));
            var indices = new List<int>(segs * segs * 6);
            for (int iv = 0; iv <= segs; iv++)
            for (int iu = 0; iu <= segs; iu++)
            {
                float u = iu / (float)segs;
                float v = iv / (float)segs;
                Vector2 xz = GaData.FieldPoint(u, v);
                float y = 0.95f + Mathf.Sin(xz.x * 0.35f + xz.y * 0.24f) * 0.025f;
                positions.Add(new Vector3(xz.x, y, xz.y));
                uvs.Add(new Vector2(u, v));
            }
            int w = segs + 1;
            for (int iv = 0; iv < segs; iv++)
            for (int iu = 0; iu < segs; iu++)
            {
                int a = iv * w + iu, b = a + 1, c = a + w, d = c + 1;
                indices.Add(a); indices.Add(c); indices.Add(b);
                indices.Add(b); indices.Add(c); indices.Add(d);
            }
            var mesh = new Mesh { name = "WheatCanopy" };
            mesh.SetVertices(positions);
            mesh.SetUVs(0, uvs);
            mesh.SetIndices(indices.ToArray(), MeshTopology.Triangles, 0);
            mesh.bounds = new Bounds(new Vector3(240f, 1f, 259f), new Vector3(780f, 4f, 780f));
            var go = GaGeo.MeshObject(root, mesh, canopyMaterial);
            go.name = "WheatCanopy";
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>Procedural canopy cover texture (port of coverTexture in
        /// farm_html/src/farm/field.ts).</summary>
        private static Texture2D MakeCoverTexture()
        {
            const int S = 256;
            var pixels = new Color32[S * S];
            var fill = new Color32(0xac, 0x83, 0x3f, 255);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = fill;
            var colors = new[]
            {
                new Color32(0xe0, 0xba, 0x6d, 255), new Color32(0xdb, 0xb2, 0x64, 255),
                new Color32(0xd9, 0xaa, 0x52, 255), new Color32(0xcc, 0xa0, 0x57, 255),
                new Color32(0xb8, 0x8a, 0x3b, 255), new Color32(0xef, 0xca, 0x7a, 255),
                new Color32(0x94, 0x73, 0x33, 255)
            };
            for (int i = 0; i < 4800; i++)
            {
                float x = GaData.PlantNoise(i, 193) * 256f;
                float y = GaData.PlantNoise(i, 398) * 256f;
                float lineWidth = 0.6f + GaData.PlantNoise(i, 203) * 1.9f;
                float x2 = x + GaData.PlantNoise(i, 154) * 3f;
                float y2 = y + 1.5f + GaData.PlantNoise(i, 54) * 5.1f;
                Color32 col = colors[i % colors.Length];
                int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x2 - x), Mathf.Abs(y2 - y))));
                float radius = lineWidth * 0.5f;
                int ri = Mathf.CeilToInt(radius);
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    float px = x + (x2 - x) * t;
                    float py = y + (y2 - y) * t;
                    for (int dy = -ri; dy <= ri; dy++)
                    for (int dx = -ri; dx <= ri; dx++)
                    {
                        if (dx * dx + dy * dy > radius * radius) continue;
                        int ix = Mathf.FloorToInt(px) + dx;
                        int iy = Mathf.FloorToInt(py) + dy;
                        if (ix < 0 || iy < 0 || ix >= S || iy >= S) continue;
                        pixels[iy * S + ix] = col;
                    }
                }
            }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "WheatCover" };
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        private void RefreshHarvestTexture()
        {
            harvestTex.SetPixelData(Tiles, 0);
            harvestTex.Apply(false);
        }

        // ---------- streaming (port of update() in field.ts) ----------

        public void Update(Camera cam, float dt, bool traveling)
        {
            UpdatePulls(dt);
            if (cam == null) return;
            streamTime += dt;
            var camPos = cam.transform.position;
            var camDir = cam.transform.forward;
            bool fast = traveling;

            float nearFade = fast ? 9f : 49f;
            float farFade = fast ? 22f : 82f;
            if (canopyMaterial != null)
            {
                canopyMaterial.SetFloat("_NearFade", nearFade);
                canopyMaterial.SetFloat("_FarFade", farFade);
            }

            bool changed = firstSentinel || fast != lastTravel ||
                           (camPos - lastCamera).sqrMagnitude > 1.96f ||
                           Vector3.Dot(camDir, lastDirection) < 0.996f ||
                           streamTime - lastUpdate > 0.65f;
            if (changed)
            {
                revision++;
                Plane[] planes = GeometryUtility.CalculateFrustumPlanes(cam);
                int row = Mathf.FloorToInt((camPos.z - GaData.FieldBack) / GaData.ChunkSizeM);
                int column = Mathf.FloorToInt((camPos.x - GaData.FieldLeft(camPos.z)) / GaData.ChunkSizeM);
                int radius = Mathf.CeilToInt(FarDist / GaData.ChunkSizeM) + 2;
                visible.Clear();
                if (camPos.y < FarDist + 5f)
                {
                    int r0 = Math.Max(0, row - radius);
                    int r1 = Math.Min(GaData.ChunkColumns - 1, row + radius);
                    int c0 = Math.Max(0, column - radius - 4);
                    int c1 = Math.Min(GaData.ChunkColumns - 1, column + radius + 4);
                    for (int r = r0; r <= r1; r++)
                    for (int c = c0; c <= c1; c++)
                    {
                        Vector2 center = GaData.FieldPoint(
                            (c + 0.5f) / GaData.ChunkColumns, (r + 0.5f) / GaData.ChunkColumns);
                        var center3 = new Vector3(center.x, 0.8f, center.y);
                        float dist = Vector3.Distance(camPos, center3);
                        if (dist > FarDist) continue;
                        if (dist > 13f && !IntersectsSphere(planes, center3, 10f)) continue;
                        visible.Add(new VisibleChunk
                        {
                            Id = r * GaData.ChunkColumns + c,
                            Lod = (!fast && dist < NearDist) ? 0 : 1,
                            Distance = dist
                        });
                    }
                }
                visible.Sort((a, b) => a.Distance.CompareTo(b.Distance));
                if (visible.Count > ChunkBudget)
                    visible.RemoveRange(ChunkBudget, visible.Count - ChunkBudget);
                lastCamera = camPos;
                lastDirection = camDir;
                lastTravel = fast;
                lastUpdate = streamTime;
                firstSentinel = false;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].Visible = false;
                slots[i].Renderer.enabled = false;
            }
            int buildBudget = firstLoad ? 12 : 3;
            int created = 0;
            for (int i = 0; i < visible.Count; i++)
            {
                var cand = visible[i];
                ChunkSlot slot;
                bool has = byChunk.TryGetValue(cand.Id, out slot);
                if ((!has || slot.Lod != cand.Lod) && created < buildBudget)
                {
                    if (!has)
                    {
                        slot = AcquireSlot();
                        if (slot != null)
                        {
                            byChunk[cand.Id] = slot;
                            slot.ChunkId = cand.Id;
                        }
                    }
                    if (slot != null)
                    {
                        BuildChunk(slot, cand.Id, cand.Lod);
                        created++;
                    }
                }
                if (slot != null && slot.ChunkId == cand.Id)
                {
                    slot.Visible = true;
                    slot.Touched = revision;
                    slot.Renderer.enabled = true;
                }
            }
            firstLoad = false;
        }

        private static bool IntersectsSphere(Plane[] planes, Vector3 center, float radius)
        {
            for (int i = 0; i < planes.Length; i++)
            {
                if (planes[i].GetDistanceToPoint(center) < -radius) return false;
            }
            return true;
        }

        private ChunkSlot AcquireSlot()
        {
            ChunkSlot best = null;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot.Visible || slot.PullRefs > 0) continue;
                if (slot.ChunkId < 0) return slot;
                if (best == null || slot.Touched < best.Touched) best = slot;
            }
            if (best == null) return null;
            byChunk.Remove(best.ChunkId);
            best.ChunkId = -1;
            best.Lod = -1;
            best.Renderer.enabled = false;
            return best;
        }

        private void BuildChunk(ChunkSlot slot, int chunkId, int lod)
        {
            // Abort any in-flight pulls on this slot: the mesh is rebuilt standing.
            if (slot.PullRefs > 0) CancelPullsForSlot(slot);
            slot.Lod = lod;
            slot.ChunkId = chunkId;

            int chunkRow = chunkId / GaData.ChunkColumns;
            int chunkCol = chunkId % GaData.ChunkColumns;
            float z0 = GaData.FieldBack + chunkRow * GaData.ChunkSizeM;
            float x0 = GaData.FieldLeft(z0) + chunkCol * GaData.ChunkSizeM;
            int stride = lod == 0 ? 1 : 2;
            int segs = lod == 0 ? 3 : 1;
            bool crossed = lod == 0;

            sPos.Clear(); sUv.Clear(); sUv2.Clear(); sCol.Clear(); sNorm.Clear();
            sIdx.Clear(); sFlexN.Clear(); sH01.Clear();

            for (int lr = 0; lr < PlantsPerChunkSide; lr += stride)
            for (int lc = 0; lc < PlantsPerChunkSide; lc += stride)
            {
                int plantCol = chunkCol * PlantsPerChunkSide + lc;
                int plantRow = chunkRow * PlantsPerChunkSide + lr;
                int index = plantRow * GaData.PlantColumns + plantCol;
                Vector2 xz = GaData.PlantPosition(plantCol, plantRow);
                float x = xz.x, z = xz.y;
                float h = 0.61f + GaData.PlantNoise(index, 13) * 0.54f;
                float wave = 0.96f + Mathf.Sin(x * 0.53f + z * 0.4f) * 0.10f;
                var rot = Quaternion.Euler(
                    (GaData.PlantNoise(index, 31) - 0.5f) * 0.28f * Mathf.Rad2Deg,
                    GaData.PlantNoise(index, 114) * Mathf.PI * 2f * Mathf.Rad2Deg,
                    (GaData.PlantNoise(index, 67) - 0.52f) * 0.33f * Mathf.Rad2Deg);
                float sx = lod == 0 ? 0.85f + GaData.PlantNoise(index, 56) * 0.39f : 1.85f;
                float sy = h * wave;
                float sz = lod == 0 ? 1f : 1.85f;
                Color tint = HexColor(Palette[Mathf.Min(Palette.Length - 1,
                    Mathf.FloorToInt(GaData.PlantNoise(index, 101) * Palette.Length))]);
                float shade = 0.87f + GaData.PlantNoise(index, 406) * 0.27f;
                tint.r *= shade; tint.g *= shade; tint.b *= shade; tint.a = 1f;
                var m = Matrix4x4.TRS(new Vector3(x, 0.013f, z), rot, new Vector3(sx, sy, sz));
                EmitPlant(m, tint, sx, segs, crossed);
            }

            var mesh = slot.Filter.sharedMesh;
            mesh.Clear();
            mesh.SetVertices(sPos);
            mesh.SetNormals(sNorm);
            mesh.SetUVs(0, sUv);
            mesh.SetUVs(1, sUv2);
            mesh.SetColors(sCol);
            mesh.SetIndices(sIdx.ToArray(), MeshTopology.Triangles, 0);
            mesh.bounds = new Bounds(new Vector3(x0 + 4f, 0.8f, z0 + 4f), new Vector3(10.5f, 2.6f, 10.5f));

            if (lod == 0)
            {
                slot.BasePositions = sPos.ToArray();
                slot.CurrentPositions = sPos.ToArray();
                slot.FlexN = sFlexN.ToArray();
                slot.H01 = sH01.ToArray();
            }
            else
            {
                slot.BasePositions = null;
                slot.CurrentPositions = null;
                slot.FlexN = null;
                slot.H01 = null;
            }
        }

        /// <summary>Emits one crossed (LOD0) or single (LOD1) plant: planes
        /// 0.34×1.36 m with the web's UV/flex layout.</summary>
        private void EmitPlant(Matrix4x4 m, Color tint, float sx, int segs, bool crossed)
        {
            int planes = crossed ? 2 : 1;
            for (int plane = 0; plane < planes; plane++)
            {
                int start = sPos.Count;
                for (int r = 0; r <= segs; r++)
                {
                    float y = 1.36f * r / segs;
                    float flex = Mathf.Pow(y, 1.65f) * sx;
                    for (int c = 0; c <= 1; c++)
                    {
                        float lx = c == 0 ? -0.17f : 0.17f;
                        Vector3 local = plane == 0
                            ? new Vector3(lx, y, 0f)
                            : new Vector3(0f, y, -lx);
                        sPos.Add(m.MultiplyPoint(local));
                        sUv.Add(new Vector2(c, r / (float)segs));
                        sUv2.Add(new Vector2(0f, flex));
                        sCol.Add(tint);
                        sNorm.Add(Vector3.up);
                        sFlexN.Add(Mathf.Pow(y, 1.65f) / FlexTop);
                        sH01.Add(r / (float)segs);
                    }
                }
                for (int r = 0; r < segs; r++)
                {
                    int a = start + r * 2;
                    sIdx.Add(a); sIdx.Add(a + 2); sIdx.Add(a + 1);
                    sIdx.Add(a + 1); sIdx.Add(a + 2); sIdx.Add(a + 3);
                }
            }
        }

        // ---------- harvesting: hand-pulled ears ----------

        public bool IsTileFree(int tile) => tile >= 0 && tile < Tiles.Length && Tiles[tile] == 0;

        /// <summary>Harvests a whole tile instantly (combine header). Fires the
        /// same OnTileComplete callback as a hand pull.</summary>
        public bool HarvestTileInstant(int tile)
        {
            if (!IsTileFree(tile)) return false;
            if (currentTile == tile) CancelPulls();
            Tiles[tile] = 255;
            HarvestedTiles++;
            HarvestedEars += GaData.StalksPerTile;
            RefreshHarvestTexture();
            OnTileComplete?.Invoke(tile);
            return true;
        }

        /// <summary>Finds the ripe tile under the crosshair (aimed at ear
        /// height), falling back to a free tile right beside the player.</summary>
        public bool TryGetPullTile(Vector3 camPos, Vector3 camDir, out int tile, out Vector3 point)
        {
            tile = -1;
            point = Vector3.zero;
            if (IsPulling) return false;
            if (camDir.y < -0.02f)
            {
                float t = (0.85f - camPos.y) / camDir.y;
                if (t > 0f && t < PullReachMeters)
                {
                    var p = camPos + camDir * t;
                    int ti = GaData.CropAt(p.x, p.z);
                    if (IsTileFree(ti))
                    {
                        tile = ti;
                        point = p;
                        return true;
                    }
                }
            }
            int here = GaData.CropAt(camPos.x, camPos.z);
            if (here < 0) return false;
            int hr = here / GaData.CropColumns;
            int hc = here % GaData.CropColumns;
            float best = PullFallbackMeters * PullFallbackMeters;
            for (int r = hr - 1; r <= hr + 1; r++)
            for (int c = hc - 1; c <= hc + 1; c++)
            {
                if (r < 0 || c < 0 || r >= GaData.CropRows || c >= GaData.CropColumns) continue;
                int ti = r * GaData.CropColumns + c;
                if (!IsTileFree(ti)) continue;
                Vector2 center = GaData.CropCenter(ti);
                float dx = center.x - camPos.x;
                float dz = center.y - camPos.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < best)
                {
                    best = d2;
                    tile = ti;
                    point = new Vector3(center.x, 0.85f, center.y);
                }
            }
            return tile >= 0;
        }

        /// <summary>Starts pulling the tile's 64 ears out by hand, nearest ear
        /// first with a short stagger. Returns false if busy or already cut.</summary>
        public bool TryStartPull(int tile, Vector3 handPos)
        {
            if (IsPulling || !IsTileFree(tile)) return false;
            int tileCol = tile % GaData.CropColumns;
            int tileRow = tile / GaData.CropColumns;
            int chunkCol = tileCol / TilesPerChunkSide;
            int chunkRow = tileRow / TilesPerChunkSide;
            int chunkId = chunkRow * GaData.ChunkColumns + chunkCol;

            ChunkSlot slot;
            if (!byChunk.TryGetValue(chunkId, out slot) || slot == null)
            {
                slot = AcquireSlot();
                if (slot == null) return false;
                byChunk[chunkId] = slot;
                slot.ChunkId = chunkId;
                BuildChunk(slot, chunkId, 0);
                slot.Visible = true;
                slot.Renderer.enabled = true;
            }
            else if (slot.Lod != 0)
            {
                BuildChunk(slot, chunkId, 0);
                slot.Visible = true;
                slot.Renderer.enabled = true;
            }
            if (slot.BasePositions == null) return false;

            const int vertsPerPlant = 16; // LOD0: 2 planes × 4 rows × 2 verts
            var pending = new List<EarPull>(GaData.StalksPerTile);
            for (int r = 0; r < GaData.PlantsPerTileSide; r++)
            for (int c = 0; c < GaData.PlantsPerTileSide; c++)
            {
                int plantCol = tileCol * GaData.PlantsPerTileSide + c;
                int plantRow = tileRow * GaData.PlantsPerTileSide + r;
                int localCol = plantCol - chunkCol * PlantsPerChunkSide;
                int localRow = plantRow - chunkRow * PlantsPerChunkSide;
                int plantSlot = localRow * PlantsPerChunkSide + localCol;
                Vector2 xz = GaData.PlantPosition(plantCol, plantRow);
                int index = plantRow * GaData.PlantColumns + plantCol;
                float h = 0.61f + GaData.PlantNoise(index, 13) * 0.54f;
                float wave = 0.96f + Mathf.Sin(xz.x * 0.53f + xz.y * 0.4f) * 0.10f;
                var toHand = new Vector2(handPos.x - xz.x, handPos.z - xz.y);
                if (toHand.sqrMagnitude < 1e-6f) toHand = new Vector2(0f, 1f);
                toHand.Normalize();
                pending.Add(new EarPull
                {
                    Slot = slot,
                    VertexStart = plantSlot * vertsPerPlant,
                    VertexCount = vertsPerPlant,
                    Dir = toHand,
                    HeadPoint = new Vector3(xz.x, 0.013f + 1.36f * h * wave * 0.82f, xz.y)
                });
            }
            pending.Sort((a, b) =>
            {
                float da = (a.HeadPoint - handPos).sqrMagnitude;
                float db = (b.HeadPoint - handPos).sqrMagnitude;
                return da.CompareTo(db);
            });
            for (int i = 0; i < pending.Count; i++) pending[i].Delay = i * PullStaggerSeconds;

            pulls.AddRange(pending);
            slot.PullRefs++;
            currentTile = tile;
            earsRemaining = pending.Count;
            PullPoint = pending[0].HeadPoint;
            return true;
        }

        private void UpdatePulls(float dt)
        {
            dirtySlots.Clear();
            if (pulls.Count == 0)
            {
                PullProgress01 = 0f;
                return;
            }
            for (int i = pulls.Count - 1; i >= 0; i--)
            {
                var pull = pulls[i];
                pull.Age += dt;
                float t = (pull.Age - pull.Delay) / PullDurationSeconds;
                if (t < 0f) continue;
                if (!pull.Started)
                {
                    pull.Started = true;
                    PullPoint = pull.HeadPoint;
                    OnEarStart?.Invoke(pull.HeadPoint);
                }
                float pr = Mathf.Clamp01(t);
                float reach = Smooth01(pr / 0.45f);
                float liftPhase = Smooth01((pr - 0.45f) / 0.35f);
                float shrink = Smooth01((pr - 0.72f) / 0.28f);
                float bend = reach * 0.55f;
                float slide = liftPhase * 0.12f;
                float lift = liftPhase * 0.06f * (1f - shrink);
                var slot = pull.Slot;
                int vs = pull.VertexStart;
                for (int v = 0; v < pull.VertexCount; v++)
                {
                    Vector3 b = slot.BasePositions[vs + v];
                    float flex = slot.FlexN[vs + v];
                    float h01 = slot.H01[vs + v];
                    float tremble = Mathf.Sin(pr * 38f + v * 1.7f) * 0.008f * reach * (1f - reach);
                    float lateral = bend * flex + slide * (1f - flex * 0.5f);
                    var pos = b;
                    pos.x += pull.Dir.x * lateral + tremble;
                    pos.z += pull.Dir.y * lateral;
                    pos.y = b.y * (1f - 0.945f * shrink) + lift * h01;
                    slot.CurrentPositions[vs + v] = pos;
                }
                if (!dirtySlots.Contains(slot)) dirtySlots.Add(slot);

                if (pr >= 1f && !pull.Done)
                {
                    pull.Done = true;
                    HarvestedEars++;
                    OnEarPulled?.Invoke(pull.HeadPoint);
                    pulls.RemoveAt(i);
                    earsRemaining--;
                    if (earsRemaining <= 0) CompleteTile();
                }
            }
            for (int i = 0; i < dirtySlots.Count; i++)
            {
                var slot = dirtySlots[i];
                if (slot.CurrentPositions != null)
                    slot.Filter.sharedMesh.SetVertices(slot.CurrentPositions);
            }
            PullProgress01 = pulls.Count > 0
                ? Mathf.Clamp01((pulls[0].Age - pulls[0].Delay) / PullDurationSeconds)
                : 0f;
        }

        private void CompleteTile()
        {
            int tile = currentTile;
            currentTile = -1;
            pulls.Clear();
            PullProgress01 = 0f;
            if (tile < 0) return;
            // Release slot pull reference.
            for (int i = 0; i < slots.Count; i++)
                if (slots[i].PullRefs > 0) slots[i].PullRefs--;
            if (IsTileFree(tile))
            {
                Tiles[tile] = 255;
                HarvestedTiles++;
                RefreshHarvestTexture();
                OnTileComplete?.Invoke(tile);
            }
        }

        private void CancelPullsForSlot(ChunkSlot slot)
        {
            for (int i = pulls.Count - 1; i >= 0; i--)
            {
                if (pulls[i].Slot == slot)
                {
                    pulls[i].Done = true;
                    pulls.RemoveAt(i);
                }
            }
            slot.PullRefs = 0;
            if (currentTile >= 0 && pulls.Count == 0)
            {
                currentTile = -1;
                earsRemaining = 0;
                PullProgress01 = 0f;
                HarvestedEars = HarvestedTiles * GaData.StalksPerTile;
            }
        }

        /// <summary>Aborts the active pull (e.g. on teleport): plants stand back up.</summary>
        public void CancelPulls()
        {
            if (pulls.Count > 0)
            {
                var affected = new List<ChunkSlot>();
                for (int i = 0; i < pulls.Count; i++)
                    if (!affected.Contains(pulls[i].Slot)) affected.Add(pulls[i].Slot);
                pulls.Clear();
                for (int i = 0; i < affected.Count; i++) affected[i].PullRefs = 0;
                for (int i = 0; i < affected.Count; i++)
                {
                    var slot = affected[i];
                    if (slot.BasePositions != null && slot.CurrentPositions != null)
                    {
                        Array.Copy(slot.BasePositions, slot.CurrentPositions, slot.BasePositions.Length);
                        slot.Filter.sharedMesh.SetVertices(slot.CurrentPositions);
                    }
                }
            }
            currentTile = -1;
            earsRemaining = 0;
            PullProgress01 = 0f;
            HarvestedEars = HarvestedTiles * GaData.StalksPerTile;
        }

        public void Reseed()
        {
            CancelPulls();
            Array.Clear(Tiles, 0, Tiles.Length);
            HarvestedTiles = 0;
            HarvestedEars = 0;
            RefreshHarvestTexture();
        }
    }
}
