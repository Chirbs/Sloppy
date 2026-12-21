using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrchardShift
{
    public sealed class GaWheel
    {
        public GameObject Group;
        public float Radius;
    }

    public sealed class GaTractor
    {
        public GameObject Root;
        public List<GaWheel> Wheels = new List<GaWheel>();
    }

    public sealed class GaHay
    {
        public GameObject Root;
        public GameObject Roll;
    }

    public sealed class GaTrough
    {
        public GameObject Root;
        public List<GameObject> Ripples = new List<GameObject>();
        public List<Material> RippleMaterials = new List<Material>();
    }

    /// <summary>Props ported from farm_html/src/farm/props.ts.</summary>
    public static class GaProps
    {
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static float Deg(float rad) => rad * Mathf.Rad2Deg;

        private static Material PlainLit(string hex, float roughness = 0.88f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = new Material(shader);
            if (ColorUtility.TryParseHtmlString(hex, out Color c)) material.color = c;
            material.SetFloat("_Smoothness", 1f - roughness);
            return material;
        }

        private static Material PlainLitDouble(string hex)
        {
            var material = PlainLit(hex);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);
            return material;
        }

        public static GaTractor MakeTractor(Transform scene, GaMaterials m)
        {
            var info = GaData.Info(GaLandmark.Tractor);
            var root = GaGeo.Group(scene, "Tractor", info.X, 0f, info.Z);
            root.transform.rotation = Quaternion.Euler(0f, Deg(-0.24f), 0f);
            var body = GaGeo.Group(root.transform, "Body");
            var bt = body.transform;
            GaGeo.Box(bt, m.GreenDark, 3.66f, 0.28f, 0.87f, 0.06f, 0.74f, 0f);
            GaGeo.Box(bt, m.Green, 1.70f, 0.64f, 0.824f, -0.91f, 1.24f, 0f);
            GaGeo.Box(bt, m.Green, 1.63f, 0.12f, 0.77f, -0.90f, 1.62f, 0f);
            GaGeo.Box(bt, m.Green, 0.44f, 0.65f, 0.78f, -1.77f, 1.26f, 0f);
            GaGeo.Box(bt, m.Dark, 0.031f, 0.48f, 0.652f, -2.004f, 1.26f, 0f);
            for (int i = 0; i < 7; i++)
                GaGeo.Box(bt, m.Metal, 0.046f, 0.031f, 0.61f, -2.019f, 1.07f + i * 0.056f, 0f);
            GaGeo.Box(bt, m.Green, 0.38f, 0.21f, 1.0f, -1.95f, 0.74f, 0f);
            GaGeo.Cylinder(bt, m.Metal, 0.058f, 0.081f, 0.97f, -1.34f, 2.02f, -0.23f, 9);
            GaGeo.Cylinder(bt, m.Dark, 0.074f, 0.074f, 0.078f, -1.34f, 2.54f, -0.23f, 8);
            foreach (float side in new[] { -1f, 1f })
            {
                GaGeo.Box(bt, m.Yellow, 1.65f, 0.055f, 0.034f, -0.81f, 1.44f, side * 0.426f);
                GaGeo.Box(bt, m.GreenDark, 1.09f, 0.29f, 0.067f, -0.92f, 1.12f, side * 0.416f);
                for (int i = 0; i < 6; i++)
                    GaGeo.Box(bt, m.Green, 0.068f, 0.154f, 0.024f, -1.41f + i * 0.152f, 1.17f, side * 0.455f);
                var lampPost = GaGeo.Cylinder(bt, m.Faded, 0.111f, 0.129f, 0.085f, -1.96f, 1.37f, side * 0.48f, 10);
                lampPost.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                var lampFace = GaGeo.Cylinder(bt, m.Lamp, 0.082f, 0.082f, 0.023f, -2.011f, 1.37f, side * 0.48f, 10);
                lampFace.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                GaGeo.Box(bt, m.Green, 1.37f, 0.109f, 0.46f, 1.14f, 1.99f, side * 0.89f);
                foreach (float end in new[] { -1f, 1f })
                {
                    var mud = GaGeo.Box(bt, m.Green, 0.23f, 0.10f, 0.46f, 1.14f + end * 0.70f, 1.95f, side * 0.89f);
                    mud.transform.rotation = Quaternion.Euler(0f, 0f, Deg(-end * 0.46f));
                }
                for (int k = 0; k < 2; k++)
                    GaGeo.Box(bt, m.Metal, 0.41f, 0.051f, 0.26f, 0.29f, 0.51f + k * 0.24f, side * 0.62f);
                GaGeo.Box(bt, m.Silo, 0.103f, 0.15f, 0.069f, -0.11f, 2.48f, side * 0.79f);
                GaGeo.Beam(bt, m.Metal, V(-0.135f, 2.39f, side * 0.49f), V(-0.135f, 2.45f, side * 0.81f), 0.035f);
            }
            GaGeo.Box(bt, m.Glass, 1.12f, 0.79f, 0.91f, 0.53f, 2.05f, 0f);
            foreach (float xx in new[] { -0.06f, 1.13f })
            foreach (float zz in new[] { -0.476f, 0.476f })
            {
                GaGeo.Beam(bt, m.GreenDark, V(xx, 1.58f, zz), V(xx + 0.027f, 2.49f, zz), 0.074f);
            }
            GaGeo.Box(bt, m.Green, 1.36f, 0.134f, 1.09f, 0.55f, 2.51f, 0f);
            GaGeo.Box(bt, m.GreenDark, 1.19f, 0.063f, 0.94f, 0.55f, 2.59f, 0f);
            GaGeo.Cylinder(bt, m.Yellow, 0.082f, 0.092f, 0.12f, 0.96f, 2.663f, 0.34f, 10);
            GaGeo.Box(bt, m.Metal, 0.28f, 0.123f, 0.60f, 1.98f, 0.69f, 0f);

            var tractor = new GaTractor { Root = root };
            foreach (bool back in new[] { false, true })
            foreach (float side in new[] { -1f, 1f })
            {
                float r = back ? 0.87f : 0.54f;
                float wide = back ? 0.45f : 0.29f;
                var tire = GaGeo.Group(root.transform, "Wheel", back ? 1.18f : -1.28f, r, side * (back ? 0.92f : 0.68f));
                var wt = tire.transform;
                var tireBody = GaGeo.Cylinder(wt, m.Tire, r - 0.043f, r - 0.043f, wide, 0f, 0f, 0f, 24);
                tireBody.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                foreach (float at in new[] { -1f, 1f })
                {
                    var b1 = new GaMeshBuilder();
                    b1.AddTorus(Matrix4x4.Translate(V(0f, 0f, at * wide * 0.36f)), r * 0.72f, r * 0.125f, 28, 7, Color.white);
                    GaGeo.MeshObject(wt, b1.Build("TireTorus"), m.Tire);
                    var hub = GaGeo.Cylinder(wt, m.Yellow, r * 0.514f, r * 0.514f, wide * 0.078f, 0f, 0f, at * wide * 0.535f, 21);
                    hub.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    var b2 = new GaMeshBuilder();
                    b2.AddTorus(Matrix4x4.Translate(V(0f, 0f, at * wide * 0.59f)), r * 0.45f, r * 0.043f, 21, 5, Color.white);
                    GaGeo.MeshObject(wt, b2.Build("HubTorus"), m.Yellow);
                    var hubCentre = GaGeo.Cylinder(wt, m.GreenDark, r * 0.185f, r * 0.19f, wide * 0.134f, 0f, 0f, at * wide * 0.64f, 10);
                    hubCentre.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 1.047f;
                        var bolt = GaGeo.Cylinder(wt, m.Metal, 0.026f, 0.026f, 0.024f,
                            Mathf.Cos(a) * r * 0.29f, Mathf.Sin(a) * r * 0.29f, at * wide * 0.62f, 6);
                        bolt.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    }
                }
                int lugs = back ? 20 : 15;
                for (int i = 0; i < lugs; i++)
                {
                    var lug = GaGeo.Group(wt, "Lug");
                    lug.transform.rotation = Quaternion.Euler(0f, 0f, Deg((i / (float)lugs) * Mathf.PI * 2f));
                    var lt = lug.transform;
                    foreach (float l in new[] { -1f, 1f })
                    {
                        var block = GaGeo.Box(lt, m.Tread, r * 0.162f, 0.065f, wide * 0.57f, l * 0.071f, r - 0.019f, l * wide * 0.25f);
                        block.transform.rotation = Quaternion.Euler(0f, Deg(-l * 0.49f), 0f);
                    }
                }
                tractor.Wheels.Add(new GaWheel { Group = tire, Radius = r });
            }
            return tractor;
        }

        public static GaHay MakeHay(Transform scene, GaMaterials m)
        {
            var info = GaData.Info(GaLandmark.Hay);
            var root = GaGeo.Group(scene, "Hay", info.X, 0f, info.Z);
            var rootT = root.transform;
            var hayTex = GaCanvasTextures.HayTexture();
            var hayShader = Shader.Find("Universal Render Pipeline/Lit");
            var hayMat = new Material(hayShader) { color = new Color(1f, 0xe7 / 255f, 0xb7 / 255f) };
            hayMat.SetTexture("_BaseMap", hayTex);
            hayMat.SetFloat("_Smoothness", 0.12f);
            var bandMat = PlainLit("#806633");
            var lashMat = PlainLit("#cb9b53");

            var stack = GaGeo.Group(rootT, "Stack");
            var st = stack.transform;
            for (int i = 0; i < 5; i++)
            {
                int ix = i % 3;
                int iy = i / 3;
                float ox = ix * 0.89f + iy * 0.22f;
                float oy = 0.25f + iy * 0.49f;
                GaGeo.Box(st, hayMat, 0.88f, 0.47f, 0.68f, ox, oy, -0.83f);
                foreach (float side in new[] { -1f, 1f })
                {
                    GaGeo.Box(st, bandMat, 0.018f, 0.468f, 0.685f, ox + side * 0.27f, oy, -0.83f);
                    GaGeo.Box(st, bandMat, 0.019f, 0.019f, 0.685f, ox + side * 0.27f, oy + 0.235f, -0.83f);
                }
            }
            foreach (float xx in new[] { -0.45f, 1.11f, 2.12f })
                GaGeo.Box(st, m.Timber, 0.16f, 0.13f, 0.78f, xx + 0.32f, 0.079f, -0.86f);

            var roll = GaGeo.Group(rootT, "Roll", 0.34f, 0.68f, 0.50f);
            roll.transform.rotation = Quaternion.Euler(0f, Deg(-0.17f), 0f);
            var rollT = roll.transform;
            var rollBody = GaGeo.Cylinder(rollT, hayMat, 0.68f, 0.68f, 0.98f, 0f, 0f, 0f, 30);
            rollBody.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            foreach (float side in new[] { -1f, 1f })
            {
                var torusBuilder = new GaMeshBuilder();
                torusBuilder.AddTorus(Matrix4x4.Translate(V(0f, 0f, side * 0.39f)), 0.661f, 0.031f, 36, 6, Color.white);
                GaGeo.MeshObject(rollT, torusBuilder.Build("RollBand"), bandMat);
                var spiral = new List<Vector3>();
                for (int i = 0; i < 106; i++)
                {
                    float t = i * 0.29f;
                    float r = 0.057f + i * 0.00524f;
                    spiral.Add(V(r * Mathf.Cos(t), r * Mathf.Sin(t), side * 0.49f));
                }
                var tubeBuilder = new GaMeshBuilder();
                tubeBuilder.AddTube(spiral.ToArray(), 0.016f, 5, Color.white);
                GaGeo.MeshObject(rollT, tubeBuilder.Build("RollLash"), lashMat);
            }
            return new GaHay { Root = root, Roll = roll };
        }

        private static void FenceLine(Transform parent, GaMaterials m, Vector2[] stations, GaRandom rng, bool withColliders = false)
        {
            for (int i = 0; i < stations.Length; i++)
            {
                float x = stations[i].x;
                float z = stations[i].y;
                float h = 1.08f + (float)rng.Next() * 0.15f;
                float y = GaData.TerrainY(x, z);
                var post = GaGeo.Cylinder(parent, m.Timber, 0.104f, 0.119f, h, x, y + h * 0.5f, z, 5);
                post.transform.rotation = Quaternion.Euler(0f, 0f, Deg(((float)rng.Next() - 0.5f) * 0.13f));
                if (i == 0) continue;
                float tx = stations[i - 1].x;
                float tz = stations[i - 1].y;
                float ty = GaData.TerrainY(tx, tz);
                foreach (float rail in new[] { 0.43f, 0.84f })
                {
                    GaGeo.Beam(parent, i % 5 != 0 ? m.Faded : m.Timber,
                        V(x, y + rail, z - 0.015f),
                        V(tx, ty + rail + ((float)rng.Next() - 0.5f) * 0.13f, tz - 0.015f),
                        0.112f, 0.108f);
                }
            }
        }

        public static GameObject MakeFences(Transform scene, GaMaterials m)
        {
            var fixedGroup = GaGeo.Group(scene, "Fences");
            var ft = fixedGroup.transform;
            var rng = new GaRandom(373u);
            var lane = new List<Vector2>();
            for (float z = 31f; z > GaData.FieldBack + 1f; z -= 2.45f)
                lane.Add(new Vector2(GaData.FieldLeft(z) - 4.05f - Mathf.Sin(z * 0.36f) * 0.08f, z));
            FenceLine(ft, m, lane.ToArray(), rng);
            var gateInfo = GaData.Info(GaLandmark.Gate);
            float gx = gateInfo.X, gz = gateInfo.Z;
            FenceLine(ft, m, new[]
            {
                new Vector2(-20.4f, -6.52f), new Vector2(-18.3f, -6.34f),
                new Vector2(-16.39f, -6.37f), new Vector2(gx - 1.23f, gz)
            }, rng);
            FenceLine(ft, m, new[]
            {
                new Vector2(gx + 1.23f, gz), new Vector2(-10.04f, -6.09f), new Vector2(-8.01f, -6.38f),
                new Vector2(-5.86f, -6.57f), new Vector2(-3.54f, -6.89f)
            }, rng);
            FenceLine(ft, m, new[]
            {
                new Vector2(19.3f, -5.92f), new Vector2(21.5f, -5.95f), new Vector2(23.65f, -6.33f),
                new Vector2(25.8f, -6.75f), new Vector2(28.2f, -7.27f), new Vector2(30.44f, -7.63f),
                new Vector2(32.7f, -8.05f)
            }, rng);
            FenceLine(ft, m, new[]
            {
                new Vector2(-24.4f, -15.2f), new Vector2(-22.8f, -17.4f), new Vector2(-20.8f, -19.44f),
                new Vector2(-18.4f, -20.3f), new Vector2(-16.1f, -20.63f), new Vector2(-13.9f, -20.97f),
                new Vector2(-11.6f, -21.6f), new Vector2(-9.4f, -21.8f), new Vector2(-7.6f, -21.55f)
            }, rng);
            FenceLine(ft, m, new[]
            {
                new Vector2(23.9f, 1.2f), new Vector2(25.21f, 3.3f), new Vector2(25.5f, 5.52f),
                new Vector2(25.7f, 8.0f), new Vector2(26.54f, 10.33f), new Vector2(26.8f, 12.81f),
                new Vector2(27.45f, 15.12f), new Vector2(27.35f, 17.30f), new Vector2(27.48f, 19.54f),
                new Vector2(27.83f, 21.88f), new Vector2(27.62f, 24.1f), new Vector2(27.57f, 26.49f)
            }, rng);

            var gate = GaGeo.Group(scene, "Gate", gx - 1.15f, 0.025f, gz);
            var gt = gate.transform;
            foreach (float ht in new[] { 0.26f, 0.56f, 0.87f })
                GaGeo.Beam(gt, m.Faded, V(0.10f, ht, 0f), V(2.27f, ht, 0f), 0.099f, 0.117f);
            foreach (float side in new[] { 0.12f, 2.19f })
                GaGeo.Beam(gt, m.Timber, V(side, 0.16f, 0.01f), V(side, 0.99f, 0.01f), 0.119f);
            GaGeo.Beam(gt, m.Faded, V(0.14f, 0.22f, 0.065f), V(2.21f, 0.92f, 0.065f), 0.091f, 0.064f);
            GaGeo.Box(gt, m.Metal, 0.23f, 0.052f, 0.053f, 2.16f, 0.68f, 0.09f);
            return gate;
        }

        public static GaTrough MakeTrough(Transform scene, GaMaterials m)
        {
            var info = GaData.Info(GaLandmark.Trough);
            var root = GaGeo.Group(scene, "Trough", info.X, 0f, info.Z);
            var rt = root.transform;
            var baseGroup = GaGeo.Group(rt, "Base");
            var bt = baseGroup.transform;
            foreach (float side in new[] { -1f, 1f })
            {
                GaGeo.Box(bt, m.Timber, 2.04f, 0.46f, 0.11f, 0f, 0.36f, side * 0.45f);
                GaGeo.Box(bt, m.Timber, 0.11f, 0.46f, 0.91f, side * 1.0f, 0.36f, 0f);
                GaGeo.Box(bt, m.Metal, 0.063f, 0.52f, 0.108f, side * 0.77f, 0.34f, -0.47f);
                GaGeo.Box(bt, m.Metal, 0.061f, 0.52f, 0.108f, side * 0.77f, 0.34f, 0.48f);
                GaGeo.Box(bt, m.Faded, 2.09f, 0.08f, 0.14f, 0f, 0.619f, side * 0.45f);
            }
            GaGeo.Box(bt, m.Dark, 2.02f, 0.14f, 0.93f, 0f, 0.139f, 0f);
            var waterShader = Shader.Find("Universal Render Pipeline/Lit");
            var waterMat = new Material(waterShader) { color = new Color(0x52 / 255f, 0x67 / 255f, 0x51 / 255f) };
            waterMat.SetFloat("_Smoothness", 0.79f);
            waterMat.SetFloat("_Metallic", 0.4f);
            waterMat.SetColor("_EmissionColor", new Color(0x97 / 255f, 0xa2 / 255f, 0x8b / 255f, 1f) * 0.09f);
            waterMat.EnableKeyword("_EMISSION");
            GaGeo.Box(bt, waterMat, 1.91f, 0.036f, 0.804f, 0f, 0.526f, 0f);

            var trough = new GaTrough { Root = root };
            for (int i = 0; i < 3; i++)
            {
                var rippleMat = GaWorldBuilder.MakeBasicTransparent(new Color(0xdd / 255f, 0xe9 / 255f, 0xcf / 255f, 0f), null);
                var builder = new GaMeshBuilder();
                builder.AddRingFlat(Matrix4x4.identity, 0.43f, 0.46f, 38, Color.white);
                var ripple = GaGeo.MeshObject(rt, builder.Build("Ripple"), rippleMat, 0f, 0.549f, 0f);
                ripple.SetActive(false);
                var rend = ripple.GetComponent<MeshRenderer>();
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                trough.Ripples.Add(ripple);
                trough.RippleMaterials.Add(rippleMat);
            }
            return trough;
        }

        public static void MakeFlowers(Transform scene, GaMaterials m)
        {
            var root = GaGeo.Group(scene, "Flowers");
            var rng = new GaRandom(721u);
            var stalkMat = PlainLit("#657232");
            var petalMats = new[] { PlainLit("#e6ac37"), PlainLit("#f5c250"), PlainLit("#bc862b") };
            var daisyMats = new[] { PlainLit("#e9d6a2"), PlainLit("#bc96c2"), PlainLit("#af775d"), PlainLit("#d6bb8d") };
            var leafMats = new[] { PlainLitDouble("#788742"), PlainLitDouble("#677437") };
            var builders = new Dictionary<Material, GaMeshBuilder>();
            GaMeshBuilder BuilderFor(Material mat)
            {
                if (!builders.TryGetValue(mat, out var b))
                {
                    b = new GaMeshBuilder();
                    builders[mat] = b;
                }
                return b;
            }

            void Leaf(Matrix4x4 parentM, float y, float side, Material color)
            {
                var local = Matrix4x4.TRS(new Vector3(side * 0.12f, y, 0f),
                    Quaternion.Euler(0f, 0f, Deg(side * 0.29f)),
                    new Vector3(0.16f, 0.052f, 0.087f));
                BuilderFor(color).AddEllipsoid(parentM * local, 6, 4, Color.white);
            }

            void Sunflower(float x, float z, float h)
            {
                float ry = ((float)rng.Next() - 0.5f) * 1.88f;
                float rz = ((float)rng.Next() - 0.5f) * 0.36f;
                var atM = Matrix4x4.TRS(new Vector3(x, GaData.TerrainY(x, z), z),
                    Quaternion.Euler(0f, Deg(ry), Deg(rz)), Vector3.one);
                BuilderFor(stalkMat).AddPole(atM.MultiplyPoint(V(0f, 0f, 0f)), atM.MultiplyPoint(V(0.025f, h, -0.017f)), 0.019f, 0.012f, 6, Color.white);
                for (int k = 0; k < 3; k++)
                    Leaf(atM, h * (0.33f + k * 0.16f), k % 2 != 0 ? -1f : 1f, leafMats[k % 2]);
                float tiltX = -0.14f - (float)rng.Next() * 0.45f;
                var headM = atM * Matrix4x4.TRS(new Vector3(0.025f, h, -0.01f), Quaternion.Euler(Deg(tiltX), 0f, 0f), Vector3.one);
                float radius = 0.072f + (float)rng.Next() * 0.065f;
                for (int p = 0; p < 13; p++)
                {
                    float yaw = p * Mathf.PI * 2f / 13f;
                    var petalM = headM * Matrix4x4.TRS(
                        new Vector3(Mathf.Cos(yaw) * radius * 1.24f, Mathf.Sin(yaw) * radius * 1.24f, 0f),
                        Quaternion.Euler(0f, 0f, Deg(yaw)),
                        new Vector3(radius * 0.72f, radius * 0.26f, radius * 0.18f));
                    BuilderFor(petalMats[p % 3]).AddEllipsoid(petalM, 6, 4, Color.white);
                }
                var centreM = headM * Matrix4x4.TRS(new Vector3(0f, 0f, 0.021f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
                BuilderFor(m.Dark).AddCappedCylinder(centreM, radius, radius, 0.068f, 12, Color.white);
            }

            for (int i = 0; i < 54; i++)
            {
                float z = -2.58f + (float)rng.Next() * 22.5f;
                Sunflower(GaData.FieldLeft(z) - 3.68f - (float)rng.Next() * 1.05f, z, 0.57f + (float)rng.Next() * 0.85f);
            }
            for (int i = 0; i < 23; i++)
                Sunflower(18.75f + (float)rng.Next() * 6.3f, -5.78f - (float)rng.Next() * 1.32f, 0.55f + (float)rng.Next() * 0.69f);

            for (int i = 0; i < 135; i++)
            {
                int type = i % 4;
                float z = -6.46f + (float)rng.Next() * 2.87f;
                float x = -19.75f + (float)rng.Next() * 16.8f;
                if (i > 48 && i < 106)
                {
                    z = 4f + (float)rng.Next() * 24f;
                    x = GaData.FieldLeft(z) - (i % 3 != 0 ? 4.15f : 0.24f) - (float)rng.Next() * (i % 3 != 0 ? 1.37f : 0.31f);
                }
                else if (i >= 106)
                {
                    z = -7.2f + (float)rng.Next() * 1.3f;
                    x = 16.23f + (float)rng.Next() * 12.5f;
                }
                float y = GaData.TerrainY(x, z);
                float h = 0.23f + (float)rng.Next() * 0.42f;
                BuilderFor(stalkMat).AddPole(V(x, y, z), V(x + 0.035f, y + h, z - 0.039f), 0.012f, 0.006f, 4, Color.white);
                float r = 0.036f + (float)rng.Next() * 0.038f;
                float rz = (float)rng.Next() * 0.21f;
                var m4 = Matrix4x4.TRS(new Vector3(x + 0.039f, y + h, z - 0.04f),
                    Quaternion.Euler(0f, 0f, Deg(rz)),
                    new Vector3(r * 1.29f, r * (type == 1 ? 1.75f : 0.47f), r));
                BuilderFor(daisyMats[type]).AddEllipsoid(m4, 6, 4, Color.white);
            }

            foreach (var pair in builders)
            {
                var go = GaGeo.MeshObject(root.transform, pair.Value.Build("Flowers"), pair.Key);
                var rend = go.GetComponent<MeshRenderer>();
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = true;
            }
        }

        public static GameObject MakeBalloon(Transform scene, GaMaterials m)
        {
            var info = GaData.Info(GaLandmark.Balloon);
            var root = GaGeo.Group(scene, "Balloon", info.X, 21.85f, info.Z);
            var rt = root.transform;
            var cloth = new[] { PlainLit("#a65542"), PlainLit("#e4c994"), PlainLit("#944638"), PlainLit("#eacf9d") };
            var profile = new[]
            {
                new Vector2(0.13f, -1.31f), new Vector2(0.22f, -1.14f), new Vector2(0.56f, -0.90f),
                new Vector2(0.93f, -0.53f), new Vector2(1.27f, -0.01f), new Vector2(1.36f, 0.51f),
                new Vector2(1.24f, 0.96f), new Vector2(0.92f, 1.28f), new Vector2(0.53f, 1.49f),
                new Vector2(0.15f, 1.60f), new Vector2(0.0f, 1.63f)
            };
            for (int i = 0; i < 16; i++)
            {
                float arc = Mathf.PI * 2f / 16f;
                var builder = new GaMeshBuilder();
                builder.AddLathe(Matrix4x4.identity, profile, 4, arc * i, arc, Color.white);
                GaGeo.MeshObject(rt, builder.Build("BalloonCloth"), cloth[i % cloth.Length]);
                if (i % 4 == 0)
                {
                    float a = i * arc + Mathf.PI * 0.25f;
                    float vx = Mathf.Sin(a);
                    float vz = Mathf.Cos(a);
                    GaGeo.Pole(rt, m.Timber, V(vx * 0.44f, -1.01f, vz * 0.44f), V(vx * 0.34f, -2.14f, vz * 0.34f), 0.021f, 0.017f, 6);
                }
            }
            GaGeo.Box(rt, m.Timber, 0.65f, 0.50f, 0.63f, 0f, -2.31f, 0f);
            GaGeo.Box(rt, m.Faded, 0.69f, 0.087f, 0.67f, 0f, -2.06f, 0f);
            GaGeo.Box(rt, m.Dark, 0.58f, 0.04f, 0.56f, 0f, -2.00f, 0f);
            return root;
        }
    }
}
