using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrchardShift
{
    public sealed class GaStalk
    {
        public Vector3 Base;
        public Quaternion Rotation;
        public Vector3 Scale;
        public Color Tint;
        public float StubbleScaleY;
        public float StubbleYaw;
        public bool Harvested;
    }

    public sealed class GaWheatPatch
    {
        public int Index;
        public bool SinglePlane;
        public int GlobalOffset;
        public List<GaStalk> Stalks = new List<GaStalk>();
        public GameObject WheatObject;
        public GameObject StubbleObject;
        public Vector2 Center;
    }

    /// <summary>
    /// The wheat field. Distribution matches makeWheat() in farm_html exactly
    /// (same seeded RNG stream), but stalks are kept individually addressable so
    /// the first-person player gathers them one ear at a time.
    /// </summary>
    public sealed class GaWheatField
    {
        private Transform parent;
        private Material wheatMaterial;
        private Material stubbleMaterial;
        public List<GaWheatPatch> Patches = new List<GaWheatPatch>();
        public int TotalStalks { get; private set; }
        public int HarvestedCount { get; private set; }

        private static Color HexColor(uint hex)
        {
            float r = ((hex >> 16) & 0xFF) / 255f;
            float g = ((hex >> 8) & 0xFF) / 255f;
            float b = (hex & 0xFF) / 255f;
            return new Color(r, g, b, 1f);
        }

        public static GaWheatField Build(Transform parentTransform, Texture2D wheatTexture, bool[] restored = null)
        {
            var field = new GaWheatField();
            field.parent = parentTransform;
            field.wheatMaterial = GaWorldBuilder.MakeBreezeMaterial(wheatTexture, Color.white, 0.27f, 0.118f, 0.095f, -0.025f, true);
            field.stubbleMaterial = GaStructures.PlainLit("#b28f4b", 1f);
            var rng = new GaRandom(1019u);
            var palette = new[] { 0xffeac4u, 0xf6c981u, 0xffda9cu, 0xd9ad63u, 0xffe7b4u, 0xd0a465u, 0xffeaccu };
            int global = 0;
            for (int i = 0; i < GaData.CropTotal; i++)
            {
                int row = i / GaData.CropColumns;
                int col = i % GaData.CropColumns;
                var patch = new GaWheatPatch
                {
                    Index = i,
                    SinglePlane = row == 0,
                    GlobalOffset = global,
                    Center = GaData.CropCenter(i)
                };
                int nu = Mathf.RoundToInt(17f - row * 1.85f);
                const int nv = 32;
                for (int v = 0; v < nv; v++)
                for (int u = 0; u < nu; u++)
                for (int n = 0; n < 2; n++)
                {
                    float gu = (u + (float)rng.Next()) / nu;
                    float gv = (v + (float)rng.Next()) / nv;
                    float z = GaData.FieldBack + ((row + gv) / (float)GaData.CropRows) * (GaData.FieldFront - GaData.FieldBack);
                    float left = GaData.FieldLeft(z);
                    float x = left + ((col + gu) / (float)GaData.CropColumns) * (GaData.FieldRight - left);
                    uint variant = palette[Mathf.FloorToInt((float)rng.Next() * palette.Length)];
                    float region = 0.91f + Mathf.Sin(z * 0.48f + x * 0.62f) * 0.11f + (float)rng.Next() * 0.12f;
                    bool outskirts = x - left < 0.38f || GaData.FieldRight - x < 0.35f || z - GaData.FieldBack < 0.65f;
                    float h = (0.56f + Mathf.Pow((float)rng.Next(), 0.63f) * 0.65f) * (outskirts ? 0.79f : 1f) * (row == 0 ? 0.91f : 1f);
                    float baseY = 0.004f - (float)rng.Next() * 0.02f;
                    float sx = 0.68f + (float)rng.Next() * 0.55f;
                    float sz = 0.70f + (float)rng.Next() * 0.55f;
                    float rx = ((float)rng.Next() - 0.50f) * 0.32f;
                    float ry = (float)rng.Next() * Mathf.PI * 2f;
                    float rz = ((float)rng.Next() - 0.52f) * 0.38f;
                    float shade = 0.8f + (float)rng.Next() * 0.41f + Mathf.Sin(x * 0.51f + z * 0.36f) * 0.087f;
                    Color tint = HexColor(variant);
                    tint.r *= shade; tint.g *= shade; tint.b *= shade;
                    var stalkRng = new GaRandom((uint)(9000 + global));
                    patch.Stalks.Add(new GaStalk
                    {
                        Base = new Vector3(x, baseY, z),
                        Rotation = Quaternion.Euler(rx * Mathf.Rad2Deg, ry * Mathf.Rad2Deg, rz * Mathf.Rad2Deg),
                        Scale = new Vector3(sx, h * region, sz),
                        Tint = tint,
                        StubbleScaleY = 0.5f + (float)stalkRng.Next() * 0.65f,
                        StubbleYaw = (float)stalkRng.Next() * 6.28f,
                        Harvested = restored != null && global < restored.Length && restored[global]
                    });
                    global++;
                }
                // Consume the prototype's cut-patch RNG stream so later patches line up.
                for (int k = 0; k < 130; k++)
                {
                    rng.Next(); rng.Next(); rng.Next(); rng.Next();
                }
                field.Patches.Add(patch);
            }
            field.TotalStalks = global;
            foreach (var patch in field.Patches)
            {
                foreach (var stalk in patch.Stalks)
                    if (stalk.Harvested) field.HarvestedCount++;
                field.RebuildPatch(patch);
            }
            return field;
        }

        private const float HalfWidth = 0.1495f;
        private static readonly float FlexMid = Mathf.Pow(0.68f, 1.65f);
        private static readonly float FlexTop = Mathf.Pow(1.36f, 1.65f);

        private void AddWheatPlane(GaMeshBuilder builder, Matrix4x4 m, Color tint)
        {
            Vector3 Transform(float x, float y) => m.MultiplyPoint(new Vector3(x, y, 0f));
            // Lower half (y 0 -> 0.68) and upper half (0.68 -> 1.36), matching the
            // prototype's 1x2-segment plane so the bend matches.
            builder.AddQuadFlex(
                Transform(-HalfWidth, 0f), Transform(HalfWidth, 0f), Transform(HalfWidth, 0.68f), Transform(-HalfWidth, 0.68f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, FlexMid), new Vector2(0f, FlexMid), tint);
            builder.AddQuadFlex(
                Transform(-HalfWidth, 0.68f), Transform(HalfWidth, 0.68f), Transform(HalfWidth, 1.36f), Transform(-HalfWidth, 1.36f),
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, FlexMid), new Vector2(0f, FlexMid), new Vector2(0f, FlexTop), new Vector2(0f, FlexTop), tint);
        }

        public void RebuildPatch(GaWheatPatch patch)
        {
            var wheat = new GaMeshBuilder();
            var stubble = new GaMeshBuilder();
            var cross = Matrix4x4.Rotate(Quaternion.Euler(0f, 0.49f * Mathf.PI * Mathf.Rad2Deg, 0f));
            foreach (var stalk in patch.Stalks)
            {
                if (!stalk.Harvested)
                {
                    var m = Matrix4x4.TRS(stalk.Base, stalk.Rotation, stalk.Scale);
                    AddWheatPlane(wheat, m, stalk.Tint);
                    if (!patch.SinglePlane) AddWheatPlane(wheat, m * cross, stalk.Tint);
                }
                else
                {
                    Vector3 basePoint = new Vector3(stalk.Base.x, -0.02f, stalk.Base.z);
                    var rot = Quaternion.Euler(0f, stalk.StubbleYaw * Mathf.Rad2Deg, 0.17f * Mathf.Rad2Deg);
                    Vector3 tip = basePoint + rot * new Vector3(0f, 0.23f * stalk.StubbleScaleY + 0.02f, 0f);
                    stubble.AddPole(basePoint, tip, 0.021f, 0.0001f, 3, Color.white);
                }
            }

            if (patch.WheatObject == null)
            {
                patch.WheatObject = GaGeo.MeshObject(parent, wheat.Build("Wheat" + patch.Index), wheatMaterial);
                patch.StubbleObject = GaGeo.MeshObject(parent, stubble.Build("Stubble" + patch.Index), stubbleMaterial);
                foreach (var go in new[] { patch.WheatObject, patch.StubbleObject })
                {
                    var rend = go.GetComponent<MeshRenderer>();
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rend.receiveShadow = false;
                }
            }
            else
            {
                ReplaceMesh(patch.WheatObject, wheat.Build("Wheat" + patch.Index));
                ReplaceMesh(patch.StubbleObject, stubble.Build("Stubble" + patch.Index));
            }
            patch.StubbleObject.SetActive(HasHarvested(patch));
        }

        private static bool HasHarvested(GaWheatPatch patch)
        {
            foreach (var s in patch.Stalks)
                if (s.Harvested) return true;
            return false;
        }

        private static void ReplaceMesh(GameObject go, Mesh mesh)
        {
            var filter = go.GetComponent<MeshFilter>();
            var old = filter.sharedMesh;
            filter.sharedMesh = mesh;
            if (old != null) UnityEngine.Object.Destroy(old);
        }

        /// <summary>Gathers one ear: hides the stalk, shows its stubble, returns the burst point.</summary>
        public bool HarvestStalk(GaWheatPatch patch, int stalkIndex, out Vector3 burstPoint)
        {
            burstPoint = Vector3.zero;
            if (stalkIndex < 0 || stalkIndex >= patch.Stalks.Count) return false;
            var stalk = patch.Stalks[stalkIndex];
            if (stalk.Harvested) return false;
            stalk.Harvested = true;
            HarvestedCount++;
            burstPoint = AimPoint(stalk);
            RebuildPatch(patch);
            return true;
        }

        public static Vector3 AimPoint(GaStalk stalk)
        {
            return stalk.Base + Vector3.up * (0.68f * stalk.Scale.y);
        }

        public bool FindTarget(Vector3 camPos, Vector3 camDir, float maxDist, out GaWheatPatch patch, out int stalkIndex, out Vector3 stalkPoint)
        {
            patch = null;
            stalkIndex = -1;
            stalkPoint = Vector3.zero;
            float best = float.MaxValue;
            float cosLimit = Mathf.Cos(13f * Mathf.Deg2Rad);
            foreach (var p in Patches)
            {
                float dx = p.Center.x - camPos.x;
                float dz = p.Center.y - camPos.z;
                if (dx * dx + dz * dz > 64f) continue;
                for (int i = 0; i < p.Stalks.Count; i++)
                {
                    var stalk = p.Stalks[i];
                    if (stalk.Harvested) continue;
                    Vector3 aim = AimPoint(stalk);
                    Vector3 to = aim - camPos;
                    float dist = to.magnitude;
                    if (dist > maxDist || dist >= best) continue;
                    if (Vector3.Dot(to / dist, camDir) < cosLimit) continue;
                    best = dist;
                    patch = p;
                    stalkIndex = i;
                    stalkPoint = aim;
                }
            }
            return patch != null;
        }

        public bool[] ExportHarvested()
        {
            var data = new bool[TotalStalks];
            foreach (var patch in Patches)
            for (int i = 0; i < patch.Stalks.Count; i++)
                data[patch.GlobalOffset + i] = patch.Stalks[i].Harvested;
            return data;
        }

        public void Reseed()
        {
            HarvestedCount = 0;
            foreach (var patch in Patches)
            {
                foreach (var stalk in patch.Stalks) stalk.Harvested = false;
                RebuildPatch(patch);
            }
        }
    }

    public static class GaVegetation
    {
        private static Color HexColor(uint hex)
        {
            float r = ((hex >> 16) & 0xFF) / 255f;
            float g = ((hex >> 8) & 0xFF) / 255f;
            float b = (hex & 0xFF) / 255f;
            return new Color(r, g, b, 1f);
        }

        public static readonly Vector2[] TreePositions =
        {
            new Vector2(-17.35f, 1.15f), new Vector2(-23.8f, -5.4f), new Vector2(-21.4f, -15.3f),
            new Vector2(-16.9f, -19.1f), new Vector2(-8.7f, -17.5f), new Vector2(0.7f, -19.3f),
            new Vector2(4.8f, -18.6f), new Vector2(17.9f, -17.9f), new Vector2(21.7f, -12.8f),
            new Vector2(27.2f, -9.4f), new Vector2(31f, -0.1f), new Vector2(27.6f, 12.2f),
            new Vector2(29.1f, 23.8f), new Vector2(25.3f, 35.7f), new Vector2(-11.1f, 25.1f),
            new Vector2(-18.1f, 14.3f), new Vector2(-18.7f, 8.3f), new Vector2(-9.4f, 32.4f),
            new Vector2(1.3f, 39.8f), new Vector2(13.8f, 42.2f), new Vector2(-13.8f, 10.7f)
        };

        private static readonly float[] TreeHeights =
        {
            10.8f, 11.6f, 9.2f, 7.2f, 8.4f, 10.9f, 8.1f, 11.6f, 8.8f, 11.2f,
            9.7f, 8.4f, 8.0f, 9.9f, 8.2f, 6.8f, 6.0f, 9.0f, 8.9f, 10.7f, 12.5f
        };

        private static Color BladeColor(Color paletteColor, float light)
        {
            return new Color(paletteColor.r * light, paletteColor.g * light, paletteColor.b * light * 0.91f, 1f);
        }

        public static void MakeGrass(Transform parent)
        {
            var rng = new GaRandom(8721u);
            // One blade star: 5 blades, 2 triangles each.
            var bladeVerts = new List<Vector3>();
            var bladeLights = new List<float>();
            var bladeFlex = new List<float>();
            var lightRamp = new[] { 0.55f, 0.61f, 0.82f, 0.57f, 0.85f, 1.12f };
            for (int b = 0; b < 5; b++)
            {
                float yaw = b * 2.4f;
                float x = Mathf.Cos(yaw);
                float z = Mathf.Sin(yaw);
                float h = 0.23f + (float)rng.Next() * 0.32f;
                float w = 0.022f + (float)rng.Next() * 0.035f;
                float tip = 0.11f + (float)rng.Next() * 0.10f;
                var bl = new Vector3(-w * z, 0f, w * x);
                var br = new Vector3(w * z, 0f, -w * x);
                var mid = new Vector3(x * tip * 0.40f, h * 0.64f, z * tip * 0.40f);
                var tp = new Vector3(x * tip, h, z * tip);
                bladeVerts.Add(bl); bladeVerts.Add(br); bladeVerts.Add(mid);
                bladeVerts.Add(bl); bladeVerts.Add(mid); bladeVerts.Add(tp);
                bladeLights.AddRange(lightRamp);
                bladeFlex.Add(0f); bladeFlex.Add(0f); bladeFlex.Add(Mathf.Pow(h * 0.64f, 1.65f));
                bladeFlex.Add(0f); bladeFlex.Add(Mathf.Pow(h * 0.64f, 1.65f)); bladeFlex.Add(Mathf.Pow(h, 1.65f));
            }
            var palette = new[] { 0x93934au, 0x82843fu, 0xb4a75bu, 0xa8a259u, 0x777c3du, 0x647637u, 0x85834du };
            var builder = new GaMeshBuilder();
            int placed = 0;
            for (int n = 0; n < 25000 && placed < 7600; n++)
            {
                float x, z;
                if (n < 3000)
                {
                    z = GaData.FieldBack + (float)rng.Next() * 32f;
                    x = GaData.FieldLeft(z) - (float)rng.Next() * 6.2f;
                    float dist = GaData.FieldLeft(z) - x;
                    if (dist > 0.54f && dist < 3.48f && rng.Next() > 0.027) continue;
                }
                else if (n < 5800)
                {
                    x = -28f + (float)rng.Next() * 57f;
                    z = -6.7f + (float)rng.Next() * 8.10f;
                    if (z < -0.45f && z > -3.48f && rng.Next() > 0.073) continue;
                }
                else
                {
                    x = -42f + (float)rng.Next() * 84f;
                    z = -35f + (float)rng.Next() * 77f;
                    if (x > -18f && x < 27f && z > -15f && z < -3.0f && rng.Next() > 0.15) continue;
                }
                if (GaData.CropPatchAt(x, z) >= 0) continue;
                float scale = 0.38f + Mathf.Pow((float)rng.Next(), 1.5f) * 0.98f;
                float yawDeg = (float)rng.Next() * 360f;
                Color pcol = HexColor(palette[Mathf.FloorToInt((float)rng.Next() * palette.Length)]);
                var m = Matrix4x4.TRS(new Vector3(x, GaData.TerrainY(x, z) - 0.02f, z),
                    Quaternion.Euler(0f, yawDeg, 0f), new Vector3(scale, scale, scale));
                for (int i = 0; i < bladeVerts.Count; i += 3)
                {
                    var v0 = m.MultiplyPoint(bladeVerts[i]);
                    var v1 = m.MultiplyPoint(bladeVerts[i + 1]);
                    var v2 = m.MultiplyPoint(bladeVerts[i + 2]);
                    builder.AddTriangleFlexColors(v0, v1, v2,
                        Vector2.zero, Vector2.zero, Vector2.zero,
                        new Vector2(0f, bladeFlex[i]), new Vector2(0f, bladeFlex[i + 1]), new Vector2(0f, bladeFlex[i + 2]),
                        BladeColor(pcol, bladeLights[i]), BladeColor(pcol, bladeLights[i + 1]), BladeColor(pcol, bladeLights[i + 2]));
                }
                placed++;
            }
            var material = GaWorldBuilder.MakeBreezeMaterial(null, Color.white, 0f, 0.144f, 0.002f, -0.025f, false);
            var go = GaGeo.MeshObject(parent, builder.Build("Grass"), material);
            var rend = go.GetComponent<MeshRenderer>();
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadow = false;
        }

        /// <summary>Oak trees with canopy-atlas tufts (port of makeTrees()). Returns the orchard tree group.</summary>
        public static GameObject MakeTrees(Transform parent, GaMaterials m, Texture2D canopy, Texture2D shadowTexture)
        {
            var leafMaterial = GaWorldBuilder.MakeBreezeMaterial(canopy,
                new Color(0xe4 / 255f, 0xdf / 255f, 0xad / 255f, 1f), 0.41f, 0f, 0f, 0f, false);
            var rng = new GaRandom(5432u);
            var orchardPos = TreePositions[0];
            var orchard = GaGeo.Group(parent, "Orchard", orchardPos.x, 0f, orchardPos.y);
            var orchardBark = new GaMeshBuilder();
            var orchardLeaves = new GaMeshBuilder();
            var sharedBark = new GaMeshBuilder();
            var sharedLeaves = new GaMeshBuilder();

            void Tuft(GaMeshBuilder leaves, Matrix4x4 baseM, float x, float y, float z, float size, float lean, float lit, int pair = 3)
            {
                float spin = (float)rng.Next() * Mathf.PI;
                int variant = Mathf.FloorToInt((float)rng.Next() * 4f);
                for (int j = 0; j < pair; j++)
                {
                    float sy = 0.77f + (float)rng.Next() * 0.21f;
                    float rx = ((float)rng.Next() - 0.5f) * 0.55f;
                    float ry = spin + j * (Mathf.PI / pair);
                    var local = Matrix4x4.TRS(new Vector3(x, y, z),
                        Quaternion.Euler(rx * Mathf.Rad2Deg, ry * Mathf.Rad2Deg, lean * Mathf.Rad2Deg),
                        new Vector3(size, size * sy, size));
                    var mm = baseM * local;
                    float tu = variant % 2;
                    float tv = variant < 2 ? 1f : 0f;
                    Vector2 AtlasPin(float u, float v) => new Vector2((u * 0.986f + tu + 0.007f) * 0.5f, (v * 0.986f + tv + 0.007f) * 0.5f);
                    float shade = 0.92f + j * 0.075f;
                    float topT = lit * shade;
                    float botT = lit * 0.72f * shade;
                    var colTop = new Color(topT, topT * 0.993f, topT * 0.83f, 1f);
                    var colBot = new Color(botT, botT * 0.993f, botT * 0.83f, 1f);
                    Vector3 Corner(float cx, float cy) => mm.MultiplyPoint(new Vector3(cx, cy, 0f));
                    leaves.AddQuadFlexColors(
                        Corner(-0.5f, -0.5f), Corner(0.5f, -0.5f), Corner(0.5f, 0.5f), Corner(-0.5f, 0.5f),
                        AtlasPin(0f, 0f), AtlasPin(1f, 0f), AtlasPin(1f, 1f), AtlasPin(0f, 1f),
                        Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero,
                        colBot, colBot, colTop, colTop);
                }
            }

            void Pole(GaMeshBuilder bark, Matrix4x4 baseM, Vector3 a, Vector3 b, float r1, float r2, int sides = 8)
            {
                bark.AddPole(baseM.MultiplyPoint(a), baseM.MultiplyPoint(b), r1, r2, sides, Color.white);
            }

            for (int i = 0; i < TreePositions.Length; i++)
            {
                float x = TreePositions[i].x;
                float z = TreePositions[i].y;
                float h = TreeHeights[i];
                bool isOrchard = i == 0;
                var bark = isOrchard ? orchardBark : sharedBark;
                var leaves = isOrchard ? orchardLeaves : sharedLeaves;
                var baseM = isOrchard ? Matrix4x4.identity
                    : Matrix4x4.TRS(new Vector3(x, GaData.TerrainY(x, z), z), Quaternion.identity, Vector3.one);

                var rootP = new Vector3(0f, -0.11f, 0f);
                var bole = new Vector3(-h * 0.032f, h * 0.33f, h * 0.021f);
                var fork = new Vector3(h * 0.025f, h * 0.53f, 0f);
                Pole(bark, baseM, rootP, bole, h * 0.053f, h * 0.032f, 9);
                Pole(bark, baseM, bole, fork, h * 0.032f, h * 0.024f, 9);
                Pole(bark, baseM, fork, new Vector3(-0.13f, h * 0.81f, 0.14f), h * 0.024f, h * 0.007f, 8);
                for (int j = 0; j < 7; j++)
                {
                    float angle = j * Mathf.PI * 2f / 7f + (float)rng.Next() * 0.42f;
                    float radius = h * (0.19f + (float)rng.Next() * 0.16f);
                    float bx = Mathf.Cos(angle) * radius;
                    float bz = Mathf.Sin(angle) * radius;
                    float by = h * (0.60f + (float)rng.Next() * 0.17f);
                    var bend = new Vector3(bx * 0.54f, by - h * 0.11f, bz * 0.54f);
                    var tip = new Vector3(bx, by, bz);
                    Pole(bark, baseM, j % 3 != 0 ? fork : bole, bend, h * 0.015f, h * 0.010f);
                    Pole(bark, baseM, bend, tip, h * 0.01f, h * 0.003f);
                    Tuft(leaves, baseM, bx, by + h * 0.04f, bz, h * (0.44f + (float)rng.Next() * 0.15f), (float)rng.Next() - 0.5f, 0.79f + (float)rng.Next() * 0.30f);
                    Tuft(leaves, baseM, bx * 0.68f - h * 0.06f, by + h * 0.16f, bz * 0.68f, h * (0.34f + (float)rng.Next() * 0.12f), (float)rng.Next() - 0.5f, 0.96f + (float)rng.Next() * 0.18f, 2);
                    if (j < 5)
                    {
                        var rootTip = new Vector3(Mathf.Cos(angle) * (h * 0.11f), 0.014f, Mathf.Sin(angle) * (h * 0.11f));
                        Pole(bark, baseM, new Vector3(0f, h * 0.055f, 0f), rootTip, h * 0.021f, h * 0.004f, 5);
                    }
                }
                Tuft(leaves, baseM, 0f, h * 0.91f, 0f, h * 0.53f, 0.11f, 1.18f);
                if (i < 14 || i == TreePositions.Length - 1)
                    GaWorldBuilder.SoftShadow(parent, shadowTexture, x + 0.47f, z - 0.35f, h * 1.53f, h * 0.96f, 0.58f);
            }

            // Distant northern treeline.
            for (int i = 0; i < 39; i++)
            {
                float x = -61f + (i + (float)rng.Next()) * 3.13f;
                float z = -29f - (float)rng.Next() * 9.2f;
                float y = GaData.TerrainY(x, z);
                float h = 3.8f + (float)rng.Next() * 5.0f;
                var trunkM = Matrix4x4.TRS(new Vector3(x, y + h * 0.34f, z), Quaternion.identity, Vector3.one);
                sharedBark.AddCappedCylinder(trunkM, h * 0.035f, 0.041f, h * 0.69f, 6, Color.white);
                Tuft(sharedLeaves, Matrix4x4.identity, x, y + h * 0.72f, z, h * 0.91f, (float)rng.Next() - 0.5f, 0.58f + (float)rng.Next() * 0.24f, 2);
                Tuft(sharedLeaves, Matrix4x4.identity, x - h * 0.17f, y + h * 0.89f, z + 0.12f, h * 0.47f, (float)rng.Next() - 0.5f, 0.62f + (float)rng.Next() * 0.24f, 2);
            }
            // Scattered valley ring.
            for (int i = 0; i < 95; i++)
            {
                float angle = i * 2.399f;
                float radius = 34f + (float)rng.Next() * 38f;
                float x = Mathf.Sin(angle) * radius;
                float z = Mathf.Cos(angle) * (radius + 5f);
                float y = GaData.TerrainY(x, z);
                float h = 2.6f + (float)rng.Next() * 5.0f;
                var trunkM = Matrix4x4.TRS(new Vector3(x, y + h * 0.34f, z), Quaternion.identity, Vector3.one);
                sharedBark.AddCappedCylinder(trunkM, h * 0.041f, 0.055f, h * 0.72f, 6, Color.white);
                Tuft(sharedLeaves, Matrix4x4.identity, x, y + h * 0.72f, z, h * 0.98f, (float)rng.Next() - 0.5f, 0.65f + (float)rng.Next() * 0.32f, 2);
                if (z < -20f)
                    Tuft(sharedLeaves, Matrix4x4.identity, x - 0.62f, y + h * 0.95f, z, h * 0.58f, 0f, 0.81f, 2);
            }

            void FinishMesh(GameObject go)
            {
                var rend = go.GetComponent<MeshRenderer>();
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var orchardBarkGo = GaGeo.MeshObject(orchard.transform, orchardBark.Build("OrchardBark"), m.Bark);
            orchardBarkGo.GetComponent<MeshRenderer>().receiveShadow = true;
            var orchardLeafGo = GaGeo.MeshObject(orchard.transform, orchardLeaves.Build("OrchardLeaves"), leafMaterial);
            FinishMesh(orchardLeafGo);
            var sharedBarkGo = GaGeo.MeshObject(parent, sharedBark.Build("TreeBark"), m.Bark);
            sharedBarkGo.GetComponent<MeshRenderer>().receiveShadow = true;
            var sharedLeafGo = GaGeo.MeshObject(parent, sharedLeaves.Build("TreeLeaves"), leafMaterial);
            FinishMesh(sharedLeafGo);
            return orchard;
        }
    }
}
