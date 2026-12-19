using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrchardShift
{
    public sealed class OrchardWorldBuilder
    {
        private static readonly Color[] FruitColors =
        {
            new Color(.78f, .10f, .075f), new Color(.53f, .69f, .19f),
            new Color(.98f, .73f, .12f), new Color(.98f, .38f, .07f),
            new Color(.38f, .20f, .48f), new Color(.82f, .40f, .20f)
        };
        private static readonly string[] FruitNames = { "Яблоко", "Груша", "Лимон", "Апельсин", "Слива", "Персик" };
        private static readonly string[] SkyboxPaths = { "Skyboxes/orchard_dawn", "Skyboxes/greenhouse_morning", "Skyboxes/citrus_coast", "Skyboxes/highland_terraces", "Skyboxes/autumn_orchard", "Skyboxes/night_blossom" };
        private static readonly Color[] BallColors =
        {
            new Color(.94f, .10f, .38f), new Color(.12f, .62f, .93f),
            new Color(.99f, .72f, .08f), new Color(.20f, .75f, .39f),
            new Color(.98f, .34f, .08f), new Color(.48f, .27f, .83f)
        };
        private readonly FarmGame game;
        private readonly int expansion;
        private readonly System.Random random = new System.Random(84019);
        private Transform worldRoot;
        private Material grass;
        private Material soil;
        private Material bark;
        private Material leaf;
        private Material[] canopyMaterials;
        private Material lanternMaterial;
        private Material turquoise;
        private Material[] fruitMaterials;
        private Material blueWall;
        private Material berryWall;
        private Material goldMetal;
        private Material darkMetal;
        private Material[] ballMaterials;
        private Material wheatMaterial;
        private Material wheatSeedMaterial;
        public WheatPatch Wheat { get; private set; }

        public static void ApplyRegion(int deliveryCount)
        {
            int region = Mathf.Min(Mathf.Max(deliveryCount / 30, 0), SkyboxPaths.Length - 1);
            var panorama = Resources.Load<Texture2D>(SkyboxPaths[region]);
            var shader = Shader.Find("Skybox/Panoramic");
            if (panorama == null || shader == null) return;
            var sky = new Material(shader);
            sky.SetTexture("_MainTex", panorama);
            sky.SetFloat("_Exposure", region == 5 ? .74f : 1.08f);
            sky.SetFloat("_Mapping", 1f);
            RenderSettings.skybox = sky;
            DynamicGI.UpdateEnvironment();
        }

        public OrchardWorldBuilder(FarmGame owner, int expansionLevel)
        {
            game = owner;
            expansion = expansionLevel;
        }

        public void Build()
        {
            worldRoot = new GameObject("Orchard Shift — world").transform;
            CreateMaterials();
            CreateSkyAndSun();
            CreateGround();
            CreateDistantScenery();
            CreatePackingHall();
            CreateOrchard();
            CreateWheatAndCombine();
            CreateBarnDropoff();
            CreateLightingAccents();
        }

        private void CreateMaterials()
        {
            grass = Material("#66834a", .86f);
            grass.mainTexture = ProceduralTexture(new Color(.24f, .35f, .17f), new Color(.49f, .59f, .28f), 2);
            grass.mainTextureScale = new Vector2(28, 28);
            soil = Material("#766249", .94f);
            soil.mainTexture = ProceduralTexture(new Color(.25f, .19f, .12f), new Color(.48f, .36f, .22f), 3);
            soil.mainTextureScale = new Vector2(18, 18);
            bark = Material("#513b2c", .9f);
            leaf = Material("#477348", .68f);
            leaf.mainTexture = ProceduralTexture(new Color(.16f, .32f, .13f), new Color(.39f, .58f, .26f), 21);
            canopyMaterials = new[] { leaf, Material("#3d6339", .76f), Material("#648247", .72f) };
            lanternMaterial = Material(new Color(1f, .72f, .38f), .55f);
            turquoise = Material("#2f9ca6", .38f);
            fruitMaterials = new Material[FruitColors.Length];
            for (int i = 0; i < fruitMaterials.Length; i++)
            {
                fruitMaterials[i] = Material(FruitColors[i], .34f);
                fruitMaterials[i].mainTexture = ProceduralTexture(FruitColors[i] * .74f, FruitColors[i] * 1.08f, i + 10);
                fruitMaterials[i].mainTextureScale = new Vector2(1, 1);
            }
            blueWall = Material("#287e9c", .62f);
            blueWall.mainTexture = ProceduralTexture(new Color(.045f, .22f, .31f), new Color(.12f, .42f, .54f), 4);
            berryWall = Material("#a92660", .32f);
            goldMetal = Material("#e6b64d", .43f);
            darkMetal = Material("#293641", .72f);
            wheatMaterial = Material("#ab8b3c", .83f);
            wheatSeedMaterial = Material("#e2bd5e", .65f);
            ballMaterials = new Material[BallColors.Length];
            for (int i = 0; i < ballMaterials.Length; i++) ballMaterials[i] = Material(BallColors[i], .22f);
        }

        private static Material Material(string color, float smoothness) => Material(Parse(color), smoothness);

        private static Material Material(Color color, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { color = color, enableInstancing = true };
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            return material;
        }

        private static Color Parse(string html)
        {
            ColorUtility.TryParseHtmlString(html, out var value);
            return value;
        }

        private static Texture2D ProceduralTexture(Color low, Color high, int seed)
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise((x + seed * 31) * .065f, (y + seed * 13) * .065f);
                float fleck = Mathf.PerlinNoise((x + seed * 7) * .23f, (y + seed * 19) * .23f) * .12f;
                pixels[y * size + x] = Color.Lerp(low, high, Mathf.Clamp01(n * .78f + fleck));
            }
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private void CreateSkyAndSun()
        {
            ApplyRegion(game.Deliveries);
            if (RenderSettings.skybox == null)
            {
                var sky = new Material(Shader.Find("Skybox/Procedural"));
                sky.SetColor("_SkyTint", new Color(.48f, .66f, .82f));
                sky.SetColor("_GroundColor", new Color(.34f, .39f, .27f));
                sky.SetFloat("_AtmosphereThickness", 1.1f);
                sky.SetFloat("_Exposure", 1.25f);
                RenderSettings.skybox = sky;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.53f, .69f, .82f);
            RenderSettings.ambientEquatorColor = new Color(.48f, .52f, .40f);
            RenderSettings.ambientGroundColor = new Color(.26f, .27f, .20f);
            var sun = new GameObject("Late morning sunlight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .88f, .70f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .82f;
            sun.transform.rotation = Quaternion.Euler(43f, -32f, 0f);
            sun.transform.SetParent(worldRoot, true);
        }

        private void CreateGround()
        {
            var field = GameObject.CreatePrimitive(PrimitiveType.Plane);
            field.name = "Rolling orchard floor";
            field.transform.SetParent(worldRoot, false);
            field.transform.position = new Vector3(0, -.18f, 10);
            field.transform.localScale = new Vector3(19, 1, 19);
            field.GetComponent<Renderer>().sharedMaterial = grass;
            var road = Box("Packed-earth lane", new Vector3(0, -.03f, 4), new Vector3(8, .12f, 78), soil, false);
            road.transform.SetParent(worldRoot, true);
            for (int side = -1; side <= 1; side += 2)
            {
                var strip = Box("Field edge", new Vector3(side * 35f, -.04f, 25f), new Vector3(12f, .1f, 80f), soil, false);
                strip.transform.SetParent(worldRoot, true);
            }
        }

        private void CreateDistantScenery()
        {
            var hill = Material("#567254", .95f);
            for (int i = 0; i < 11; i++)
            {
                float x = -95f + i * 19f;
                var mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                mound.name = "Soft distant foothill";
                mound.transform.SetParent(worldRoot, false);
                mound.transform.position = new Vector3(x, -7f, 76f + (i % 3) * 7f);
                mound.transform.localScale = new Vector3(32f + (i % 4) * 5f, 30f + (i % 5) * 3f, 24f);
                mound.GetComponent<Renderer>().sharedMaterial = hill;
                UnityEngine.Object.Destroy(mound.GetComponent<Collider>());
            }
            var cloudMat = Material(new Color(.94f, .95f, .89f), .96f);
            for (int i = 0; i < 28; i++)
            {
                var cloud = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cloud.name = "High soft cloud";
                cloud.transform.SetParent(worldRoot, false);
                cloud.transform.position = new Vector3(-70f + i * 5.4f, 35f + (i % 4) * 2f, 55f + (i % 5) * 7f);
                cloud.transform.localScale = new Vector3(10f, 2.4f, 5f);
                cloud.GetComponent<Renderer>().sharedMaterial = cloudMat;
                UnityEngine.Object.Destroy(cloud.GetComponent<Collider>());
            }
        }

        private void CreatePackingHall()
        {
            var concrete = Material("#b3b1a7", .7f);
            Box("Packing hall floor", new Vector3(0, .02f, -20), new Vector3(48, .3f, 36), concrete, true);
            float wallHeight = 10f;
            Box("Hall rear wall", new Vector3(0, wallHeight / 2f, -38), new Vector3(48, wallHeight, 1), blueWall, true);
            Box("Hall west wall", new Vector3(-24, wallHeight / 2f, -20), new Vector3(1, wallHeight, 36), blueWall, true);
            Box("Hall east wall", new Vector3(24, wallHeight / 2f, -20), new Vector3(1, wallHeight, 36), blueWall, true);
            // Leave a broad, open loading mouth so the orchard and packing hall feel connected.
            Box("Front wall left wing", new Vector3(-18, wallHeight / 2f, -2), new Vector3(12, wallHeight, 1), blueWall, true);
            Box("Front wall right wing", new Vector3(18, wallHeight / 2f, -2), new Vector3(12, wallHeight, 1), blueWall, true);
            Box("Front clerestory", new Vector3(0, 8.3f, -2), new Vector3(24, 3.4f, 1), blueWall, true);
            Box("Industrial roof", new Vector3(0, 10.2f, -20), new Vector3(48, .6f, 38), darkMetal, false);

            for (int lane = 0; lane < 4; lane++)
            {
                float x = -15f + lane * 10f;
                var belt = Box("Color-sorting conveyor", new Vector3(x, 1.05f, -20f), new Vector3(7.2f, .5f, 27f), lane % 2 == 0 ? berryWall : turquoise, true);
                belt.transform.SetParent(worldRoot, true);
                var rim1 = Box("Glossy conveyor rail", new Vector3(x - 3.65f, 1.35f, -20f), new Vector3(.32f, .72f, 27f), goldMetal, false);
                var rim2 = Box("Glossy conveyor rail", new Vector3(x + 3.65f, 1.35f, -20f), new Vector3(.32f, .72f, 27f), goldMetal, false);
                rim1.transform.SetParent(worldRoot, true); rim2.transform.SetParent(worldRoot, true);
                for (int row = 0; row < 12; row++)
                {
                    var separator = Box("Padded sorting divider", new Vector3(x, 1.35f, -32f + row * 2.2f), new Vector3(7f, .55f, .28f), row % 2 == 0 ? berryWall : blueWall, false);
                    separator.transform.SetParent(worldRoot, true);
                }
            }

            var lights = new Color[] { new Color(.64f, .88f, 1f), new Color(1f, .72f, .52f), new Color(.78f, .93f, 1f) };
            for (int i = 0; i < 12; i++)
            {
                float x = -18f + (i % 6) * 7.2f;
                float z = -33f + (i / 6) * 18f;
                var lamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lamp.name = "Glowing ceiling panel";
                lamp.transform.SetParent(worldRoot, false);
                lamp.transform.position = new Vector3(x, 9.45f, z);
                lamp.transform.localScale = new Vector3(2.8f, .12f, 1.15f);
                var lampMat = Material(lights[i % lights.Length], .35f);
                if (lampMat.HasProperty("_EmissionColor")) { lampMat.EnableKeyword("_EMISSION"); lampMat.SetColor("_EmissionColor", lights[i % lights.Length] * 1.2f); }
                lamp.GetComponent<Renderer>().sharedMaterial = lampMat;
                UnityEngine.Object.Destroy(lamp.GetComponent<Collider>());
                var light = new GameObject("Warm hall spotlight").AddComponent<Light>();
                light.type = LightType.Spot;
                light.range = 17f;
                light.spotAngle = 88f;
                light.intensity = 6.5f;
                light.color = lights[i % lights.Length];
                light.shadows = i < 2 ? LightShadows.Soft : LightShadows.None;
                light.transform.position = new Vector3(x, 9.1f, z);
                light.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                light.transform.SetParent(worldRoot, true);
            }

            // Dense, colorful fruit balls give the packing hall the rich, immersive scale of the reference image.
            var decorative = new GameObject("Instanced decorative produce").AddComponent<InstancedDecorations>();
            decorative.transform.SetParent(worldRoot, false);
            var sphere = CreateDecorativeBallMesh();
            var batches = new List<Matrix4x4>[BallColors.Length];
            for (int i = 0; i < batches.Length; i++) batches[i] = new List<Matrix4x4>(1200);
            for (int i = 0; i < 7000; i++)
            {
                int color = i % BallColors.Length;
                float x = -21f + (float)random.NextDouble() * 42f;
                float z = -35f + (float)random.NextDouble() * 29f;
                // Keep the working belts readable; decorative produce gathers in the side troughs.
                if (Mathf.Abs(x) < 4f) x += Mathf.Sign(x == 0 ? 1 : x) * (6f + (float)random.NextDouble() * 2f);
                float size = .38f + (float)random.NextDouble() * .17f;
                float y = size * .49f + (i % 7 == 0 ? .25f : 0f);
                batches[color].Add(Matrix4x4.TRS(new Vector3(x, y, z), RandomRotation(), Vector3.one * size));
            }
            for (int i = 0; i < batches.Length; i++) decorative.AddBatch(sphere, ballMaterials[i], batches[i]);
        }

        private static Mesh CreateDecorativeBallMesh()
        {
            const int latitude = 8;
            const int longitude = 12;
            var vertices = new List<Vector3>((latitude + 1) * (longitude + 1));
            var triangles = new List<int>(latitude * longitude * 6);
            for (int y = 0; y <= latitude; y++)
            {
                float v = y / (float)latitude;
                float theta = v * Mathf.PI;
                for (int x = 0; x <= longitude; x++)
                {
                    float u = x / (float)longitude;
                    float phi = u * Mathf.PI * 2f;
                    vertices.Add(new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi)) * .5f);
                }
            }
            for (int y = 0; y < latitude; y++)
            for (int x = 0; x < longitude; x++)
            {
                int a = y * (longitude + 1) + x;
                int b = a + longitude + 1;
                triangles.Add(a); triangles.Add(a + 1); triangles.Add(b);
                triangles.Add(a + 1); triangles.Add(b + 1); triangles.Add(b);
            }
            var mesh = new Mesh { name = "Low-poly instanced produce ball" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void CreateOrchard()
        {
            int columns = 5 + expansion * 2;
            int rows = 5 + Mathf.Min(expansion, 2);
            float left = -((columns - 1) * 8f) / 2f;
            int cropId = 0;
            for (int row = 0; row < rows; row++)
            for (int col = 0; col < columns; col++)
            {
                float x = left + col * 8f;
                float z = 16f + row * 9f;
                CreateTree(new Vector3(x, 0, z), row * columns + col);
                // Concentrate the current 24-piece order in six adjacent trees so each basket trip is a short, readable loop.
                if (row < 2 && Mathf.Abs(col - columns / 2) <= 1)
                {
                    for (int f = 0; f < 4; f++)
                    {
                        float angle = (f / 4f) * Mathf.PI * 2f + (col * 1.71f + row) * .4f;
                        float radius = 1.12f;
                        float y = 2.45f + f % 2 * .38f;
                        CreateFruit(new Vector3(x + Mathf.Cos(angle) * radius, y, z + Mathf.Sin(angle) * radius), cropId++, true);
                    }
                }
                for (int f = 0; f < 5; f++)
                {
                    float angle = (f / 5f) * Mathf.PI * 2f + (row + col) * .73f;
                    float radius = 1.05f + (float)random.NextDouble() * .52f;
                    float y = 2.45f + (float)random.NextDouble() * 1.22f;
                    CreateFruit(new Vector3(x + Mathf.Cos(angle) * radius, y, z + Mathf.Sin(angle) * radius), cropId++, false);
                }
            }
            for (int row = 0; row < rows + 1; row++)
            {
                float z = 12f + row * 9f;
                var path = Box("Orchard walking path", new Vector3(0, -.015f, z), new Vector3(66f, .04f, .42f), soil, false);
                path.transform.SetParent(worldRoot, true);
            }
        }

        private void CreateTree(Vector3 position, int seed)
        {
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Mature fruit tree trunk";
            trunk.transform.SetParent(worldRoot, false);
            trunk.transform.position = position + new Vector3(0, 1.55f, 0);
            trunk.transform.localScale = new Vector3(.48f, 1.65f, .48f);
            trunk.GetComponent<Renderer>().sharedMaterial = bark;
            var trunkCollider = trunk.GetComponent<CapsuleCollider>();
            trunkCollider.radius = .52f;
            trunkCollider.height = 2f;
            for (int j = 0; j < 5; j++)
            {
                var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.name = "Layered orchard foliage";
                crown.transform.SetParent(worldRoot, false);
                float ox = Mathf.Sin(seed * 4.2f + j * 2.4f) * .7f;
                float oz = Mathf.Cos(seed * 2.1f + j * 1.7f) * .65f;
                crown.transform.position = position + new Vector3(ox, 3.55f + (j % 2) * .55f, oz);
                crown.transform.localScale = new Vector3(2.15f, 1.7f, 1.9f) * (j == 0 ? 1.05f : .83f);
                crown.GetComponent<Renderer>().sharedMaterial = canopyMaterials[(seed + j) % canopyMaterials.Length];
                UnityEngine.Object.Destroy(crown.GetComponent<Collider>());
            }
        }

        private void CreateFruit(Vector3 position, int id, bool harvestable)
        {
            int type = id % FruitColors.Length;
            var fruit = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fruit.name = (harvestable ? "Harvestable " : "Decorative ") + FruitNames[type];
            fruit.transform.SetParent(worldRoot, false);
            fruit.transform.position = position;
            fruit.transform.localScale = new Vector3(.42f, .47f, .42f);
            fruit.GetComponent<Renderer>().sharedMaterial = fruitMaterials[type];
            if (harvestable)
            {
                var collider = fruit.GetComponent<SphereCollider>();
                collider.isTrigger = true;
                var crop = fruit.AddComponent<FruitCrop>();
                crop.Configure(FruitNames[type], 3 + type % 3);
                game.RegisterCrop(crop);
            }
            else UnityEngine.Object.Destroy(fruit.GetComponent<Collider>());

            var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.name = "Fruit stem";
            stem.transform.SetParent(fruit.transform, false);
            stem.transform.localPosition = new Vector3(0, .55f, 0);
            stem.transform.localScale = new Vector3(.045f, .16f, .045f);
            stem.GetComponent<Renderer>().sharedMaterial = bark;
            UnityEngine.Object.Destroy(stem.GetComponent<Collider>());
            var leafBit = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            leafBit.name = "Small fruit leaf";
            leafBit.transform.SetParent(fruit.transform, false);
            leafBit.transform.localPosition = new Vector3(.17f, .52f, 0);
            leafBit.transform.localRotation = Quaternion.Euler(0, 0, 25f);
            leafBit.transform.localScale = new Vector3(.22f, .07f, .11f);
            leafBit.GetComponent<Renderer>().sharedMaterial = leaf;
            UnityEngine.Object.Destroy(leafBit.GetComponent<Collider>());
        }

        private void CreateWheatAndCombine()
        {
            var patch = new GameObject("Golden wheat plot");
            patch.transform.SetParent(worldRoot, false);
            patch.transform.position = new Vector3(34f, 0, 29f);
            var stemMesh = CreateWheatMesh(false);
            var headMesh = CreateWheatMesh(true);
            var stems = new GameObject("Hundreds of wheat stalks");
            stems.transform.SetParent(patch.transform, false);
            stems.AddComponent<MeshFilter>().sharedMesh = stemMesh;
            stems.AddComponent<MeshRenderer>().sharedMaterial = wheatMaterial;
            var heads = new GameObject("Golden wheat ears");
            heads.transform.SetParent(patch.transform, false);
            heads.AddComponent<MeshFilter>().sharedMesh = headMesh;
            heads.AddComponent<MeshRenderer>().sharedMaterial = wheatSeedMaterial;
            var box = patch.AddComponent<BoxCollider>();
            box.center = new Vector3(3.5f, .8f, 7.5f);
            box.size = new Vector3(10f, 2.4f, 18f);
            Wheat = patch.AddComponent<WheatPatch>();
            Wheat.Configure(new[] { stems.GetComponent<MeshRenderer>(), heads.GetComponent<MeshRenderer>() }, false);
            CreateCombine(new Vector3(41f, 0, 19f));
        }

        private Mesh CreateWheatMesh(bool seedHeads)
        {
            var vertices = new List<Vector3>(seedHeads ? 18000 : 8000);
            var triangles = new List<int>(seedHeads ? 27000 : 12000);
            int plantCount = 420;
            for (int i = 0; i < plantCount; i++)
            {
                float x = (float)random.NextDouble() * 9f;
                float z = (float)random.NextDouble() * 18f;
                float height = .75f + (float)random.NextDouble() * .5f;
                float lean = ((float)random.NextDouble() - .5f) * .22f;
                if (seedHeads)
                {
                    for (int grain = 0; grain < 5; grain++)
                    {
                        float gx = x + lean * grain * .22f;
                        float gy = height + .07f - grain * .12f;
                        float gz = z + (grain % 2 == 0 ? -.055f : .055f);
                        AddQuad(vertices, triangles, new Vector3(gx - .08f, gy - .10f, gz), new Vector3(gx + .08f, gy - .10f, gz), new Vector3(gx + .06f, gy + .09f, gz), new Vector3(gx - .06f, gy + .09f, gz));
                    }
                }
                else
                {
                    AddQuad(vertices, triangles, new Vector3(x, 0, z), new Vector3(x + .08f, 0, z), new Vector3(x + lean + .025f, height, z), new Vector3(x + lean - .025f, height, z));
                    AddQuad(vertices, triangles, new Vector3(x, 0, z), new Vector3(x, 0, z + .08f), new Vector3(x + lean, height, z + .06f), new Vector3(x + lean, height, z - .02f));
                }
            }
            var mesh = new Mesh { indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddQuad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            t.Add(i); t.Add(2 + i); t.Add(1 + i);
            t.Add(i); t.Add(3 + i); t.Add(2 + i);
        }

        private void CreateCombine(Vector3 p)
        {
            var machine = new GameObject("Parked combine harvester");
            machine.transform.SetParent(worldRoot, false);
            machine.transform.position = p;
            machine.SetActive(game.CombineLevel > 0);
            game.RegisterCombine(machine);
            Box("Combine chassis", p + new Vector3(0, 1.3f, 0), new Vector3(2.2f, 1.15f, 3.0f), goldMetal, false).transform.SetParent(machine.transform, true);
            Box("Combine cab", p + new Vector3(0, 2.5f, -.45f), new Vector3(1.35f, 1.15f, 1.15f), blueWall, false).transform.SetParent(machine.transform, true);
            Box("Combine cutting header", p + new Vector3(0, .48f, 2.2f), new Vector3(4.8f, .3f, .55f), darkMetal, false).transform.SetParent(machine.transform, true);
            for (int side = -1; side <= 1; side += 2)
            for (int axle = -1; axle <= 1; axle += 2)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "Combine rubber tire";
                wheel.transform.SetParent(machine.transform, false);
                wheel.transform.position = p + new Vector3(side * 1.0f, .62f, axle * .95f);
                wheel.transform.rotation = Quaternion.Euler(0, 0, 90);
                wheel.transform.localScale = new Vector3(.58f, .23f, .58f);
                wheel.GetComponent<Renderer>().sharedMaterial = darkMetal;
                UnityEngine.Object.Destroy(wheel.GetComponent<Collider>());
            }
        }

        private void CreateBarnDropoff()
        {
            var dockMat = Material("#bd7e3b", .54f);
            Box("Ambar unloading platform", new Vector3(0, .22f, 1f), new Vector3(5.8f, .44f, 3.3f), dockMat, true);
            Box("Pallet crate", new Vector3(0, .9f, .2f), new Vector3(2.2f, 1.1f, 1.5f), Material("#8e6036", .8f), false);
            var marker = new GameObject("Delivery point — walk here to unload");
            marker.transform.SetParent(worldRoot, false);
            marker.transform.position = new Vector3(0, 2.2f, -1.2f);
            var text = marker.AddComponent<TextMesh>();
            text.text = "АМБАР  ·  СДАЧА УРОЖАЯ";
            text.fontSize = 72;
            text.characterSize = .075f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(1f, .85f, .56f);
            marker.transform.rotation = Quaternion.Euler(0, 0, 0);
        }

        private void CreateLightingAccents()
        {
            for (int i = 0; i < 8; i++)
            {
                float x = i % 2 == 0 ? -31f : 31f;
                float z = 8f + (i / 2) * 6.5f;
                var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                lamp.name = "Warm orchard path lantern";
                lamp.transform.SetParent(worldRoot, false);
                lamp.transform.position = new Vector3(x, 3.8f, z);
                lamp.transform.localScale = Vector3.one * .24f;
                if (lanternMaterial.HasProperty("_EmissionColor")) { lanternMaterial.EnableKeyword("_EMISSION"); lanternMaterial.SetColor("_EmissionColor", new Color(1f, .58f, .22f) * 1.3f); }
                lamp.GetComponent<Renderer>().sharedMaterial = lanternMaterial;
                UnityEngine.Object.Destroy(lamp.GetComponent<Collider>());
                var light = new GameObject("Soft path light").AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 7f;
                light.intensity = 1.4f;
                light.color = new Color(1f, .72f, .44f);
                light.shadows = LightShadows.None;
                light.transform.position = new Vector3(x, 3.6f, z);
                light.transform.SetParent(worldRoot, true);
            }
        }

        private GameObject Box(string name, Vector3 position, Vector3 scale, Material material, bool collision)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(worldRoot, false);
            box.transform.position = position;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision) UnityEngine.Object.Destroy(box.GetComponent<Collider>());
            return box;
        }

        private Quaternion RandomRotation() => Quaternion.Euler((float)random.NextDouble() * 25f, (float)random.NextDouble() * 360f, (float)random.NextDouble() * 25f);
    }

    public sealed class InstancedDecorations : MonoBehaviour
    {
        private readonly List<(Mesh mesh, Material material, List<Matrix4x4> matrices)> batches = new();
        public void AddBatch(Mesh mesh, Material material, List<Matrix4x4> matrices) => batches.Add((mesh, material, matrices));

        private void LateUpdate()
        {
            foreach (var batch in batches)
            {
                for (int start = 0; start < batch.matrices.Count; start += 1023)
                {
                    int count = Mathf.Min(1023, batch.matrices.Count - start);
                    var buffer = new Matrix4x4[count];
                    batch.matrices.CopyTo(start, buffer, 0, count);
                    Graphics.DrawMeshInstanced(batch.mesh, 0, batch.material, buffer, count, null, ShadowCastingMode.Off, false, gameObject.layer);
                }
            }
        }
    }
}
