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
        private const float Lod0Dist = 45f;
        private const float Lod1Dist = 140f;
        private const float Lod2Dist = 300f;
        private const float FastLod0Dist = 20f;
        private const float FastLod1Dist = 80f;
        private const float FastLod2Dist = 200f;
        private const int Lod0Budget = 128;
        private const int Lod1Budget = 240;
        private const int Lod2Budget = 480;
        private const int CacheSize = Lod0Budget + Lod1Budget + Lod2Budget + 60;
        private const int PlantsPerChunkSide = 32; // 8 m chunk / 0.25 m spacing
        private const int TilesPerChunkSide = 4;   // 8 m chunk / 2 m tile
        /// <summary>Seconds for one ear grab-and-pull cycle (upgrade-tunable).</summary>
        public float PullDurationSeconds = 0.7f;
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

        public bool IsPulling => activePull != null;
        /// <summary>Progress of the current single-ear pull (0..1).</summary>
        public float PullProgress01 { get; private set; }
        /// <summary>Where the hand grips the ear right now (world).</summary>
        public Vector3 PullGripPoint { get; private set; }
        /// <summary>0 = fingers open, 1 = fingers closed around the ear.</summary>
        public float PullGrab01 { get; private set; }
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
        private EarPull activePull;
        /// <summary>Per-tile pulled-ear bitmasks for tiles being stripped by hand
        /// (bit i = plant i of the tile already pulled out, left as stubble).</summary>
        private readonly Dictionary<int, ulong> partialPulls = new Dictionary<int, ulong>();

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
            public int Tile;
            public int PlantInTile; // 0..63
            public Vector3 HeadPoint; // standing ear-head point (world)
            public Vector3 GripStart; // hand grip point when the reach began (world)
            public Vector3 GripEnd;   // where the hand ends the pull (world)
            public float Age;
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
            canopyMaterial.SetFloat("_NearFade", 110f);
            canopyMaterial.SetFloat("_FarFade", 285f);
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

            float nearFade = fast ? 50f : 110f;
            float farFade = fast ? 170f : 285f;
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
                float lod0Dist = fast ? FastLod0Dist : Lod0Dist;
                float lod1Dist = fast ? FastLod1Dist : Lod1Dist;
                float lod2Dist = fast ? FastLod2Dist : Lod2Dist;
                int row = Mathf.FloorToInt((camPos.z - GaData.FieldBack) / GaData.ChunkSizeM);
                int column = Mathf.FloorToInt((camPos.x - GaData.FieldLeft(camPos.z)) / GaData.ChunkSizeM);
                int radius = Mathf.CeilToInt(lod2Dist / GaData.ChunkSizeM) + 2;
                visible.Clear();
                if (camPos.y < lod2Dist + 5f)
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
                        float dx = center3.x - camPos.x;
                        float dy = center3.y - camPos.y;
                        float dz = center3.z - camPos.z;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
                        if (dist > lod2Dist) continue;
                        if (dist > 13f && !IntersectsSphere(planes, center3, 11f)) continue;
                        int lod = dist < lod0Dist ? 0 : dist < lod1Dist ? 1 : 2;
                        visible.Add(new VisibleChunk
                        {
                            Id = r * GaData.ChunkColumns + c,
                            Lod = lod,
                            Distance = dist
                        });
                    }
                }
                visible.Sort((a, b) => a.Distance.CompareTo(b.Distance));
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
            int buildBudget = firstLoad ? 24 : 6;
            int created = 0;
            int used0 = 0, used1 = 0, used2 = 0;
            for (int i = 0; i < visible.Count; i++)
            {
                var cand = visible[i];
                int cap = cand.Lod == 0 ? Lod0Budget : cand.Lod == 1 ? Lod1Budget : Lod2Budget;
                int used = cand.Lod == 0 ? used0 : cand.Lod == 1 ? used1 : used2;
                if (used >= cap) continue;
                if (cand.Lod == 0) used0++; else if (cand.Lod == 1) used1++; else used2++;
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
            int stride = lod == 0 ? 1 : lod == 1 ? 2 : 4;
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
                float sx = lod == 0 ? 0.85f + GaData.PlantNoise(index, 56) * 0.39f : lod == 1 ? 1.85f : 3.3f;
                float sy = h * wave;
                float sz = lod == 0 ? 1f : lod == 1 ? 1.85f : 3.3f;
                Color tint = HexColor(Palette[Mathf.Min(Palette.Length - 1,
                    Mathf.FloorToInt(GaData.PlantNoise(index, 101) * Palette.Length))]);
                float shade = 0.87f + GaData.PlantNoise(index, 406) * 0.27f;
                tint.r *= shade; tint.g *= shade; tint.b *= shade; tint.a = 1f;
                var m = Matrix4x4.TRS(new Vector3(x, 0.013f, z), rot, new Vector3(sx, sy, sz));
                EmitPlant(m, tint, sx, segs, crossed, lod == 2 ? 1.7f : sx);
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
            if (lod == 0) ApplyPartialStubble(slot, chunkId);
        }

        /// <summary>Collapses ears already pulled from partially stripped tiles
        /// back to stubble in a freshly built LOD0 chunk.</summary>
        private void ApplyPartialStubble(ChunkSlot slot, int chunkId)
        {
            if (slot.BasePositions == null || slot.CurrentPositions == null || partialPulls.Count == 0) return;
            int chunkRow = chunkId / GaData.ChunkColumns;
            int chunkCol = chunkId % GaData.ChunkColumns;
            bool any = false;
            for (int lr = 0; lr < PlantsPerChunkSide; lr++)
            for (int lc = 0; lc < PlantsPerChunkSide; lc++)
            {
                int tileRow = chunkRow * TilesPerChunkSide + lr / GaData.PlantsPerTileSide;
                int tileCol = chunkCol * TilesPerChunkSide + lc / GaData.PlantsPerTileSide;
                int tile = tileRow * GaData.CropColumns + tileCol;
                ulong bits;
                if (!partialPulls.TryGetValue(tile, out bits)) continue;
                int plantInTile = (lr % GaData.PlantsPerTileSide) * GaData.PlantsPerTileSide + (lc % GaData.PlantsPerTileSide);
                if ((bits & (1UL << plantInTile)) == 0) continue;
                int vs = (lr * PlantsPerChunkSide + lc) * 16;
                for (int v = 0; v < 16; v++)
                    slot.CurrentPositions[vs + v].y = slot.BasePositions[vs + v].y * 0.055f;
                any = true;
            }
            if (any) slot.Filter.sharedMesh.SetVertices(slot.CurrentPositions);
        }

        /// <summary>Emits one crossed (LOD0) or single (LOD1/LOD2) plant: planes
        /// 0.34×1.36 m with the web's UV/flex layout.</summary>
        private void EmitPlant(Matrix4x4 m, Color tint, float sx, int segs, bool crossed, float flexMul)
        {
            int planes = crossed ? 2 : 1;
            for (int plane = 0; plane < planes; plane++)
            {
                int start = sPos.Count;
                for (int r = 0; r <= segs; r++)
                {
                    float y = 1.36f * r / segs;
                    float flex = Mathf.Pow(y, 1.65f) * flexMul;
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

        // ---------- harvesting: hand-pulled ears, one at a time ----------

        public bool IsTileFree(int tile) => tile >= 0 && tile < Tiles.Length && Tiles[tile] == 0;

        private static int PopCount64(ulong v)
        {
            int n = 0;
            while (v != 0) { v &= v - 1; n++; }
            return n;
        }

        /// <summary>Harvests a whole tile instantly (combine header). Fires the
        /// same per-ear and OnTileComplete callbacks as a hand pull.</summary>
        public bool HarvestTileInstant(int tile)
        {
            if (!IsTileFree(tile)) return false;
            if (activePull != null && activePull.Tile == tile) CancelPulls();
            ulong bits;
            partialPulls.TryGetValue(tile, out bits);
            int remaining = GaData.StalksPerTile - PopCount64(bits);
            partialPulls.Remove(tile);
            Tiles[tile] = 255;
            HarvestedTiles++;
            HarvestedEars += remaining;
            RefreshHarvestTexture();
            Vector2 center = GaData.CropCenter(tile);
            var center3 = new Vector3(center.x, 0.9f, center.y);
            for (int i = 0; i < remaining; i++) OnEarPulled?.Invoke(center3);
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

        /// <summary>Starts grabbing the nearest ripe ear of the tile: the hand
        /// reaches in, closes around that single ear and pulls it out.
        /// Returns false if busy or already cut.</summary>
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

            ulong bits;
            partialPulls.TryGetValue(tile, out bits);
            const int vertsPerPlant = 16;
            int bestPlant = -1;
            float bestDist = float.MaxValue;
            Vector3 bestHead = Vector3.zero;
            for (int r = 0; r < GaData.PlantsPerTileSide; r++)
            for (int c = 0; c < GaData.PlantsPerTileSide; c++)
            {
                int plantInTile = r * GaData.PlantsPerTileSide + c;
                if ((bits & (1UL << plantInTile)) != 0) continue;
                int plantCol = tileCol * GaData.PlantsPerTileSide + c;
                int plantRow = tileRow * GaData.PlantsPerTileSide + r;
                Vector2 xz = GaData.PlantPosition(plantCol, plantRow);
                int index = plantRow * GaData.PlantColumns + plantCol;
                float h = 0.61f + GaData.PlantNoise(index, 13) * 0.54f;
                float wave = 0.96f + Mathf.Sin(xz.x * 0.53f + xz.y * 0.4f) * 0.10f;
                var head = new Vector3(xz.x, 0.013f + 1.36f * h * wave * 0.82f, xz.y);
                float d = (head - handPos).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    bestPlant = plantInTile;
                    bestHead = head;
                }
            }
            if (bestPlant < 0) return false;

            int localCol = tileCol % TilesPerChunkSide * GaData.PlantsPerTileSide + bestPlant % GaData.PlantsPerTileSide;
            int localRow = tileRow % TilesPerChunkSide * GaData.PlantsPerTileSide + bestPlant / GaData.PlantsPerTileSide;

            var pullVec = handPos - bestHead;
            pullVec.y = 0f;
            if (pullVec.sqrMagnitude < 0.01f) pullVec = new Vector3(0f, 0f, 1f);
            pullVec.Normalize();
            var gripEnd = bestHead + pullVec * 0.55f + Vector3.up * 0.34f;

            activePull = new EarPull
            {
                Slot = slot,
                VertexStart = (localRow * PlantsPerChunkSide + localCol) * vertsPerPlant,
                VertexCount = vertsPerPlant,
                Tile = tile,
                PlantInTile = bestPlant,
                HeadPoint = bestHead,
                GripStart = handPos,
                GripEnd = gripEnd,
                Age = 0f
            };
            slot.PullRefs++;
            currentTile = tile;
            PullPoint = bestHead;
            PullGripPoint = handPos;
            PullGrab01 = 0f;
            PullProgress01 = 0f;
            OnEarStart?.Invoke(bestHead);
            return true;
        }

        private void UpdatePulls(float dt)
        {
            if (activePull == null)
            {
                PullProgress01 = 0f;
                PullGrab01 = 0f;
                return;
            }
            var pull = activePull;
            pull.Age += dt;
            float pr = Mathf.Clamp01(pull.Age / Mathf.Max(0.05f, PullDurationSeconds));
            float reach = Smooth01(pr / 0.32f);
            float grab = Smooth01((pr - 0.30f) / 0.14f);
            float pullK = Smooth01((pr - 0.44f) / 0.38f);
            float release = Smooth01((pr - 0.82f) / 0.18f);
            float influence = Mathf.Clamp01(grab + reach * 0.25f);

            Vector3 grip;
            if (pr < 0.44f)
                grip = Vector3.Lerp(pull.GripStart, pull.HeadPoint, reach);
            else
                grip = Vector3.Lerp(pull.HeadPoint, pull.GripEnd, pullK);
            PullGripPoint = grip;
            PullGrab01 = grab * (1f - release * 0.9f);
            PullProgress01 = pr;

            var slot = pull.Slot;
            if (slot.BasePositions != null && slot.CurrentPositions != null)
            {
                Vector3 gripOffset = grip - pull.HeadPoint;
                int vs = pull.VertexStart;
                for (int v = 0; v < pull.VertexCount; v++)
                {
                    Vector3 b = slot.BasePositions[vs + v];
                    float flex = slot.FlexN[vs + v];
                    float follow = Mathf.Pow(flex, 0.8f) * influence;
                    float tremble = Mathf.Sin(pr * 40f + v * 1.7f) * 0.008f * grab * (1f - pullK);
                    float vertical = pullK * 0.18f * (1f - flex * 0.5f) * (1f - release);
                    var pos = b;
                    pos.x += gripOffset.x * follow * (1f - release) + tremble;
                    pos.z += gripOffset.z * follow * (1f - release);
                    pos.y += gripOffset.y * follow * (1f - release) + vertical;
                    if (release > 0f)
                        pos.y = Mathf.Lerp(pos.y, b.y * 0.055f, release);
                    slot.CurrentPositions[vs + v] = pos;
                }
                slot.Filter.sharedMesh.SetVertices(slot.CurrentPositions);
            }

            if (pr >= 1f && !pull.Done)
            {
                pull.Done = true;
                FinishEar(pull);
            }
        }

        private void FinishEar(EarPull pull)
        {
            int tile = pull.Tile;
            ulong bits;
            partialPulls.TryGetValue(tile, out bits);
            bits |= 1UL << pull.PlantInTile;
            partialPulls[tile] = bits;
            HarvestedEars++;
            if (pull.Slot != null && pull.Slot.PullRefs > 0) pull.Slot.PullRefs--;
            activePull = null;
            currentTile = -1;
            PullProgress01 = 0f;
            PullGrab01 = 0f;
            OnEarPulled?.Invoke(pull.HeadPoint);
            if (bits == ulong.MaxValue)
            {
                partialPulls.Remove(tile);
                if (IsTileFree(tile))
                {
                    Tiles[tile] = 255;
                    HarvestedTiles++;
                    RefreshHarvestTexture();
                    OnTileComplete?.Invoke(tile);
                }
            }
        }

        private void CancelPullsForSlot(ChunkSlot slot)
        {
            if (activePull != null && activePull.Slot == slot)
            {
                activePull = null;
                currentTile = -1;
                PullProgress01 = 0f;
                PullGrab01 = 0f;
            }
            slot.PullRefs = 0;
        }

        /// <summary>Aborts the active pull (e.g. on teleport): the ear stands back up.</summary>
        public void CancelPulls()
        {
            if (activePull != null)
            {
                var slot = activePull.Slot;
                if (slot != null && slot.BasePositions != null && slot.CurrentPositions != null)
                {
                    Array.Copy(slot.BasePositions, activePull.VertexStart,
                        slot.CurrentPositions, activePull.VertexStart, activePull.VertexCount);
                    slot.Filter.sharedMesh.SetVertices(slot.CurrentPositions);
                }
                if (slot != null && slot.PullRefs > 0) slot.PullRefs--;
                activePull = null;
            }
            currentTile = -1;
            PullProgress01 = 0f;
            PullGrab01 = 0f;
        }

                public void Reseed()
        {
            CancelPulls();
            partialPulls.Clear();
            Array.Clear(Tiles, 0, Tiles.Length);
            HarvestedTiles = 0;
            HarvestedEars = 0;
            RefreshHarvestTexture();
        }
    }
}
