using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrchardShift
{
    public sealed class WheatWorldBuilder
    {
        private const float FieldWidth = 45f;
        private const float FieldLength = 90f;
        private const int FieldBands = 20;
        private readonly FarmGame game;
        private readonly int expansion;
        private Transform worldRoot;
        private Texture2D wheatAlbedo;
        private Material soilMaterial;
        private Material concreteMaterial;
        private Material woodMaterial;
        private Material steelMaterial;
        private Material yellowPaintMaterial;
        private Material tireMaterial;
        private Material glassMaterial;
        private Material wheatStalkMaterial;
        private Material wheatHeadMaterial;
        public WheatPatch Wheat { get; private set; }

        public WheatWorldBuilder(FarmGame owner, int expansionLevel)
        {
            game = owner;
            expansion = expansionLevel;
        }

        public void Build()
        {
            worldRoot = new GameObject("Golden Field — wheat farm").transform;
            CreateMaterials();
            CreateLightingAndHorizon();
            CreateGroundAndAccessRoad();
            CreateWheatField();
            CreateProcessingYard();
            CreateCombineHarvester();
        }

        private void CreateMaterials()
        {
            wheatAlbedo = Resources.Load<Texture2D>("Textures/wheat_albedo");
            soilMaterial = Textured("Textures/field_soil_albedo", Color.white, .08f, new Vector2(24f, 24f));
            concreteMaterial = Textured("Textures/barn_concrete_albedo", Color.white, .15f, new Vector2(8f, 5f));
            woodMaterial = Textured("Textures/weathered_wood_albedo", Color.white, .22f, Vector2.one);
            steelMaterial = Textured("Textures/galvanized_steel_albedo", Color.white, .45f, new Vector2(2f, 2f));
            steelMaterial.SetFloat("_Metallic", .9f);
            yellowPaintMaterial = Textured("Textures/harvester_yellow_paint_albedo", Color.white, .45f, new Vector2(2f, 2f));
            yellowPaintMaterial.SetFloat("_Metallic", 0f);
            tireMaterial = Textured("Textures/farm_tire_rubber_albedo", Color.white, .18f, new Vector2(1f, 1f));
            glassMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            glassMaterial.SetFloat("_Surface", 1f);
            glassMaterial.SetFloat("_Blend", 0f);
            glassMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            glassMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            glassMaterial.SetFloat("_ZWrite", 0f);
            glassMaterial.SetColor("_BaseColor", new Color(.14f, .28f, .30f, .22f));
            glassMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glassMaterial.SetOverrideTag("RenderType", "Transparent");
            glassMaterial.renderQueue = (int)RenderQueue.Transparent;
            wheatStalkMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.68f, .49f, .20f),
                enableInstancing = true
            };
            wheatHeadMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.91f, .70f, .30f),
                enableInstancing = true
            };
            SetSmoothness(wheatStalkMaterial, .25f);
            SetSmoothness(wheatHeadMaterial, .3f);
        }

        private static Material Textured(string resource, Color tint, float smoothness, Vector2 tiling)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = tint,
                enableInstancing = true,
                mainTexture = Resources.Load<Texture2D>(resource)
            };
            material.mainTextureScale = tiling;
            var normalPath = resource.Replace("_albedo", "_normal");
            var normal = Resources.Load<Texture2D>(normalPath);
            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", .6f);
                material.EnableKeyword("_NORMALMAP");
            }
            SetSmoothness(material, smoothness);
            return material;
        }

        private static void SetSmoothness(Material material, float value)
        {
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", value);
        }

        private void CreateLightingAndHorizon()
        {
            var panorama = Resources.Load<Texture2D>("Skyboxes/wheatfield_dawn");
            var panoramicShader = Shader.Find("Skybox/Panoramic");
            if (panorama != null && panoramicShader != null)
            {
                var sky = new Material(panoramicShader);
                sky.SetTexture("_MainTex", panorama);
                sky.SetFloat("_Exposure", 1f);
                sky.SetFloat("_Mapping", 1f);
                sky.SetFloat("_Rotation", 170f);
                RenderSettings.skybox = sky;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.55f, .62f, .70f);
            RenderSettings.ambientEquatorColor = new Color(.80f, .74f, .62f);
            RenderSettings.ambientGroundColor = new Color(.30f, .25f, .17f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.84f, .79f, .70f);
            RenderSettings.fogDensity = .0008f;

            var sunObject = new GameObject("Low golden-hour sun");
            sunObject.transform.SetParent(worldRoot, false);
            sunObject.transform.rotation = Quaternion.Euler(11.5f, -28f, 0f);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .88f, .71f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .82f;
            QualitySettings.shadowDistance = 120f;
            QualitySettings.shadowResolution = UnityEngine.ShadowResolution.VeryHigh;
            QualitySettings.shadowCascades = 4;
        }

        private void CreateGroundAndAccessRoad()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Cultivated earth — continuous ground";
            ground.transform.SetParent(worldRoot, false);
            ground.transform.position = new Vector3(0f, -.04f, 18f);
            ground.transform.localScale = new Vector3(28f, 1f, 28f);
            ground.GetComponent<Renderer>().sharedMaterial = soilMaterial;
            var road = CreateBox("Farm access road", new Vector3(27f, .01f, 40f), new Vector3(5f, .08f, 120f), soilMaterial, false);
            road.transform.SetParent(worldRoot, true);
            var apron = CreateBox("Concrete work yard", new Vector3(0f, -.08f, -5f), new Vector3(40f, .16f, 24f), concreteMaterial, false);
            apron.transform.SetParent(worldRoot, true);
        }

        private void CreateWheatField()
        {
            const float bandDepth = FieldLength / FieldBands;
            var plot = new GameObject("Starter field — one million harvest units");
            plot.transform.SetParent(worldRoot, false);
            plot.transform.position = new Vector3(-FieldWidth * .5f, 0f, 4f);
            var bands = new GameObject[FieldBands];
            for (int bandIndex = 0; bandIndex < FieldBands; bandIndex++)
            {
                var band = new GameObject($"Harvest strip {bandIndex + 1:00}");
                band.transform.SetParent(plot.transform, false);
                band.transform.localPosition = new Vector3(0f, 0f, bandIndex * bandDepth);
                bands[bandIndex] = band;
                if (wheatAlbedo != null)
                {
                    var bed = GameObject.CreatePrimitive(PrimitiveType.Plane);
                    bed.name = "Tiled photoreal wheat base color";
                    bed.transform.SetParent(band.transform, false);
                    bed.transform.localPosition = new Vector3(FieldWidth * .5f, -.025f, bandDepth * .5f);
                    bed.transform.localScale = new Vector3(FieldWidth * .1f, 1f, bandDepth * .1f);
                    var bedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                    {
                        mainTexture = wheatAlbedo,
                        color = Color.white,
                        enableInstancing = true
                    };
                    bedMaterial.mainTextureScale = new Vector2(48f, 8f);
                    var wheatNormal = Resources.Load<Texture2D>("Textures/wheat_normal");
                    if (wheatNormal != null)
                    {
                        bedMaterial.SetTexture("_BumpMap", wheatNormal);
                        bedMaterial.SetFloat("_BumpScale", .7f);
                        bedMaterial.EnableKeyword("_NORMALMAP");
                    }
                    bedMaterial.SetFloat("_Smoothness", .18f);
                    bed.GetComponent<Renderer>().sharedMaterial = bedMaterial;
                    UnityEngine.Object.Destroy(bed.GetComponent<Collider>());
                }

                const int stalksPerBand = 1500;
                var stalkObject = new GameObject("Wheat stems");
                stalkObject.transform.SetParent(band.transform, false);
                stalkObject.AddComponent<MeshFilter>().sharedMesh = BuildWheatMesh(false, bandIndex, stalksPerBand, FieldWidth, bandDepth);
                stalkObject.AddComponent<MeshRenderer>().sharedMaterial = wheatStalkMaterial;
                var headsObject = new GameObject("Wheat heads");
                headsObject.transform.SetParent(band.transform, false);
                headsObject.AddComponent<MeshFilter>().sharedMesh = BuildWheatMesh(true, bandIndex, stalksPerBand, FieldWidth, bandDepth);
                headsObject.AddComponent<MeshRenderer>().sharedMaterial = wheatHeadMaterial;
            }

            var fieldCollider = plot.AddComponent<BoxCollider>();
            fieldCollider.isTrigger = true;
            fieldCollider.center = new Vector3(FieldWidth * .5f, .8f, FieldLength * .5f);
            fieldCollider.size = new Vector3(FieldWidth, 2.4f, FieldLength);
            Wheat = plot.AddComponent<WheatPatch>();
            Wheat.Configure(bands, 1000000L * (1L + expansion), game.WheatRemaining);
        }

        private static Mesh BuildWheatMesh(bool heads, int band, int count, float width, float depth)
        {
            var vertices = new List<Vector3>(heads ? count * 20 : count * 8);
            var triangles = new List<int>(heads ? count * 30 : count * 12);
            var random = new System.Random(84019 + band);
            for (int i = 0; i < count; i++)
            {
                float x = (float)random.NextDouble() * width;
                float z = (float)random.NextDouble() * depth;
                float height = .78f + (float)random.NextDouble() * .46f;
                float lean = ((float)random.NextDouble() - .5f) * .22f;
                float yaw = (float)random.NextDouble() * 2f * Mathf.PI;
                float ca = Mathf.Cos(yaw);
                float sa = Mathf.Sin(yaw);
                if (heads)
                {
                    for (int grain = 0; grain < 5; grain++)
                    {
                        float gx = x + lean * grain * .22f;
                        float gy = height + .07f - grain * .12f;
                        float gz = z + (grain % 2 == 0 ? -.055f : .055f);
                        AddQuad(vertices, triangles,
                            SpinY(new Vector3(gx - .08f, gy - .1f, gz), x, z, ca, sa),
                            SpinY(new Vector3(gx + .08f, gy - .1f, gz), x, z, ca, sa),
                            SpinY(new Vector3(gx + .06f, gy + .09f, gz), x, z, ca, sa),
                            SpinY(new Vector3(gx - .06f, gy + .09f, gz), x, z, ca, sa));
                    }
                }
                else
                {
                    AddQuad(vertices, triangles,
                        SpinY(new Vector3(x, 0f, z), x, z, ca, sa),
                        SpinY(new Vector3(x + .08f, 0f, z), x, z, ca, sa),
                        SpinY(new Vector3(x + lean + .025f, height, z), x, z, ca, sa),
                        SpinY(new Vector3(x + lean - .025f, height, z), x, z, ca, sa));
                    AddQuad(vertices, triangles,
                        SpinY(new Vector3(x, 0f, z), x, z, ca, sa),
                        SpinY(new Vector3(x, 0f, z + .08f), x, z, ca, sa),
                        SpinY(new Vector3(x + lean, height, z + .06f), x, z, ca, sa),
                        SpinY(new Vector3(x + lean, height, z - .02f), x, z, ca, sa));
                }
            }
            var mesh = new Mesh { indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 SpinY(Vector3 point, float centerX, float centerZ, float cos, float sin)
        {
            float dx = point.x - centerX;
            float dz = point.z - centerZ;
            return new Vector3(centerX + dx * cos - dz * sin, point.y, centerZ + dx * sin + dz * cos);
        }

        private static void AddQuad(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
            triangles.Add(start); triangles.Add(start + 3); triangles.Add(start + 2);
        }

        private void CreateProcessingYard()
        {
            CreateStation("Приём урожая", FarmStationKind.Intake, new Vector3(-15f, 0f, -3f), woodMaterial);
            CreateStation("Обмолот", FarmStationKind.Thresher, new Vector3(-8f, 0f, -3f), yellowPaintMaterial);
            CreateStation("Очистка и сортировка", FarmStationKind.Cleaner, new Vector3(8f, 0f, -3f), steelMaterial);
            CreateStation("Зерновой рынок", FarmStationKind.Market, new Vector3(15f, 0f, -3f), concreteMaterial);
            CreateSilo(new Vector3(-19f, 0f, -9f), 7f);
            CreateSilo(new Vector3(19f, 0f, -9f), 9f);
        }

        private void CreateStation(string label, FarmStationKind kind, Vector3 position, Material finish)
        {
            var root = new GameObject(label);
            root.transform.SetParent(worldRoot, false);
            root.transform.position = position;
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 1f, 0f);
            collider.size = new Vector3(3.8f, 2.8f, 3.8f);
            root.AddComponent<FarmStation>().Configure(kind, label);

            var body = CreateBox("Machine housing", Vector3.zero, new Vector3(3f, 1.55f, 2.65f), finish, false);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, .9f, 0f);
            var hopper = CreateBox("Feed hopper", Vector3.zero, new Vector3(2.2f, .65f, 1.8f), steelMaterial, false);
            hopper.transform.SetParent(root.transform, false);
            hopper.transform.localPosition = new Vector3(0f, 2f, 0f);
            var belt = CreateBox("Short grain conveyor", Vector3.zero, new Vector3(1.2f, .16f, 3.6f), steelMaterial, false);
            belt.transform.SetParent(root.transform, false);
            belt.transform.localPosition = new Vector3(0f, .22f, 1.4f);
            for (int side = -1; side <= 1; side += 2)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "Conveyor drum";
                wheel.transform.SetParent(root.transform, false);
                wheel.transform.localPosition = new Vector3(side * 1.62f, .65f, 0f);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(.52f, .2f, .52f);
                wheel.GetComponent<Renderer>().sharedMaterial = steelMaterial;
                UnityEngine.Object.Destroy(wheel.GetComponent<Collider>());
            }
            CreateSign(root.transform, label);
        }

        private void CreateSign(Transform parent, string label)
        {
            var sign = new GameObject("Station sign");
            sign.transform.SetParent(parent, false);
            sign.transform.localPosition = new Vector3(0f, 3f, -1.7f);
            sign.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            var board = CreateBox("Sign board", new Vector3(0f, 3f, -1.63f), new Vector3(4.2f, .72f, .08f), woodMaterial, false);
            board.transform.SetParent(parent, false);
            for (int post = -1; post <= 1; post += 2)
            {
                var strut = CreateBox("Sign post", new Vector3(post * 1.35f, 1.32f, -1.63f), new Vector3(.07f, 2.64f, .07f), woodMaterial, false);
                strut.transform.SetParent(parent, false);
            }
            var text = sign.AddComponent<TextMesh>();
            var signFont = Resources.Load<Font>("Fonts/FiraSans-Bold");
            text.font = signFont != null ? signFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = label.ToUpperInvariant();
            text.fontSize = 48;
            text.characterSize = .07f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(1f, .88f, .62f);
            text.fontStyle = signFont != null ? FontStyle.Normal : FontStyle.Bold;
        }

        private void CreateSilo(Vector3 position, float height)
        {
            var silo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            silo.name = "Galvanized grain silo";
            silo.transform.SetParent(worldRoot, false);
            silo.transform.position = position + Vector3.up * (height * .5f);
            silo.transform.localScale = new Vector3(3.5f, height * .5f, 3.5f);
            silo.GetComponent<Renderer>().sharedMaterial = steelMaterial;
            UnityEngine.Object.Destroy(silo.GetComponent<Collider>());
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            roof.name = "Silo roof";
            roof.transform.SetParent(worldRoot, false);
            roof.transform.position = position + Vector3.up * (height + .25f);
            roof.transform.localScale = new Vector3(3.8f, .28f, 3.8f);
            roof.GetComponent<Renderer>().sharedMaterial = yellowPaintMaterial;
            UnityEngine.Object.Destroy(roof.GetComponent<Collider>());
        }

        private void CreateCombineHarvester()
        {
            var machine = new GameObject("Combine harvester — locked upgrade");
            machine.transform.SetParent(worldRoot, false);
            machine.transform.position = new Vector3(29f, 0f, 16f);
            machine.AddComponent<Rigidbody>();
            var vehicleCollider = machine.AddComponent<BoxCollider>();
            vehicleCollider.center = new Vector3(0f, 1.5f, .4f);
            vehicleCollider.size = new Vector3(5.8f, 3.2f, 6.2f);
            machine.AddComponent<FarmVehicle>();
            machine.SetActive(game.CombineLevel > 0);
            game.RegisterCombine(machine);
            CreateVehiclePart(machine.transform, "Main chassis", new Vector3(0f, 1.55f, 0f), new Vector3(3.1f, 1.65f, 4.2f), yellowPaintMaterial);
            CreateVehiclePart(machine.transform, "Cab roof", new Vector3(0f, 3.85f, -.72f), new Vector3(2f, .16f, 1.9f), yellowPaintMaterial);
            CreateVehiclePart(machine.transform, "Front windshield", new Vector3(0f, 3.05f, .12f), new Vector3(1.68f, 1.35f, .06f), glassMaterial);
            CreateVehiclePart(machine.transform, "Rear windshield", new Vector3(0f, 3.05f, -1.62f), new Vector3(1.68f, 1.35f, .06f), glassMaterial);
            CreateVehiclePart(machine.transform, "Left cab window", new Vector3(-.92f, 3.05f, -.72f), new Vector3(.06f, 1.35f, 1.65f), glassMaterial);
            CreateVehiclePart(machine.transform, "Right cab window", new Vector3(.92f, 3.05f, -.72f), new Vector3(.06f, 1.35f, 1.65f), glassMaterial);
            CreateVehiclePart(machine.transform, "Cab dashboard", new Vector3(0f, 2.25f, -.05f), new Vector3(1.55f, .22f, .5f), steelMaterial);
            CreateVehiclePart(machine.transform, "Header cutter", new Vector3(0f, .62f, 3.2f), new Vector3(5.6f, .32f, .75f), steelMaterial);
            for (int side = -1; side <= 1; side += 2)
            for (int axle = -1; axle <= 1; axle += 2)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "Combine wheel";
                wheel.transform.SetParent(machine.transform, false);
                wheel.transform.localPosition = new Vector3(side * 1.4f, .72f, axle * 1.3f);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(.78f, .34f, .78f);
                wheel.GetComponent<Renderer>().sharedMaterial = tireMaterial;
                UnityEngine.Object.Destroy(wheel.GetComponent<Collider>());
            }
        }

        private void CreateVehiclePart(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.Destroy(part.GetComponent<Collider>());
        }

        private GameObject CreateBox(string name, Vector3 position, Vector3 scale, Material material, bool collision)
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
    }
}
