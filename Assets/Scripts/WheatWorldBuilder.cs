using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrchardShift
{
    public sealed class WheatWorldBuilder
    {
        private const float FieldWidth = 45f;
        private const float BandDepth = 4.5f;
        private const int BandsPerLevel = 20;
        private const int MaxBands = 80;
        private const int StalksPerBand = 1500;
        private const int NearStalksPerBand = 4500;
        private const int DenseBands = 6;

        private readonly FarmGame game;
        private int expansion;
        private Transform worldRoot;
        private GameObject plotRoot;
        private Texture2D wheatAlbedo;
        private Material soilMaterial;
        private Material concreteMaterial;
        private Material woodMaterial;
        private Material barnSidingMaterial;
        private Material roadMaterial;
        private Material steelMaterial;
        private Material yellowPaintMaterial;
        private Material tireMaterial;
        private Material glassMaterial;
        private Material wheatStalkMaterial;
        private Material wheatHeadMaterial;
        private Material canopyA;
        private Material barkMaterial;
        private Material stubbleMaterial;
        private Material canopyB;
        private Material canopyC;
        private Material roofMaterial;
        private Material hayMaterial;
        private Material waterMaterial;
        private Material hillMaterial;
        private Material wireMaterial;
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
            long total = GameBalance.StarterUnits * (1L + expansion);
            CreateWheatField(total, Math.Max(0L, Math.Min(total, game.WheatRemaining)));
            CreateProcessingYard();
            CreateCombineHarvester();
            CreateBarn();
            CreateFarmSilo();
            CreateScannedRocks();
            CreateScannedFarmProps();
            CreateTrees();
            CreateHayAndCrates();
            CreatePowerLines();
            CreatePond();
            CreateHills();
            CreateClouds();
            CreateGrass();
            Butterflies.Create(worldRoot);
        }

        /// <summary>Rebuilds the field with more strips after a field expansion purchase.</summary>
        public void RebuildField(int fieldLevel, long total, long remaining)
        {
            expansion = fieldLevel;
            if (plotRoot != null)
            {
                plotRoot.SetActive(false);
                UnityEngine.Object.Destroy(plotRoot);
            }
            CreateWheatField(total, remaining);
        }

        // ------------------------------------------------------------------ materials

        private void CreateMaterials()
        {
            wheatAlbedo = Resources.Load<Texture2D>("Textures/wheat_albedo");
            soilMaterial = Textured("Textures/field_soil_albedo", Color.white, .08f, new Vector2(140f, 140f));
            roadMaterial = Textured("Textures/field_soil_albedo", Color.white, .08f, new Vector2(2f, 100f));
            barnSidingMaterial = Textured("Textures/barn_red_siding_albedo", Color.white, .16f, new Vector2(2f, 2f));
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
            Shader wheatShader = Shader.Find("Custom/WindLit");
            if (wheatShader == null) wheatShader = Shader.Find("Universal Render Pipeline/Lit");
            wheatStalkMaterial = new Material(wheatShader)
            {
                color = new Color(.68f, .49f, .20f),
                enableInstancing = true
            };
            wheatHeadMaterial = new Material(wheatShader)
            {
                color = new Color(.91f, .70f, .30f),
                enableInstancing = true
            };
            SetSmoothness(wheatStalkMaterial, .25f);
            SetSmoothness(wheatHeadMaterial, .3f);
            var wheatHeadTexture = Resources.Load<Texture2D>("Textures/wheat_head_albedo");
            if (wheatHeadTexture != null)
            {
                wheatHeadMaterial.mainTexture = wheatHeadTexture;
                wheatHeadMaterial.color = Color.white;
                wheatHeadMaterial.SetFloat("_AlphaClip", 1f);
                wheatHeadMaterial.SetFloat("_Cutoff", .3f);
                wheatHeadMaterial.SetFloat("_Cull", (float)CullMode.Off);
                wheatHeadMaterial.EnableKeyword("_ALPHATEST_ON");
                wheatHeadMaterial.SetOverrideTag("RenderType", "TransparentCutout");
                wheatHeadMaterial.renderQueue = (int)RenderQueue.AlphaTest;
            }
            else Debug.LogWarning("Missing wheat head texture; using geometric fallback.");

            canopyA = PlainWind(new Color(.24f, .42f, .16f), .18f, .5f);
            canopyB = PlainWind(new Color(.31f, .50f, .19f), .18f, .5f);
            canopyC = PlainWind(new Color(.20f, .37f, .15f), .18f, .5f);
            barkMaterial = PlainWind(new Color(.34f, .26f, .17f), .2f, .12f);
            stubbleMaterial = new Material(WindSoftShader())
            {
                mainTexture = GrassTexture(),
                color = new Color(.92f, .80f, .52f)
            };
            stubbleMaterial.SetFloat("_AlphaClip", 1f);
            stubbleMaterial.SetFloat("_Cutoff", .3f);
            stubbleMaterial.EnableKeyword("_ALPHATEST_ON");
            stubbleMaterial.SetOverrideTag("RenderType", "TransparentCutout");
            stubbleMaterial.renderQueue = (int)RenderQueue.AlphaTest;
            stubbleMaterial.SetFloat("_Cull", (float)CullMode.Off);
            SetSmoothness(stubbleMaterial, .1f);
            if (stubbleMaterial.HasProperty("_WindStrength")) stubbleMaterial.SetFloat("_WindStrength", .3f);
            roofMaterial = Textured("Textures/worn_corrugated_iron_albedo", Color.white, .22f, new Vector2(3f, 4f));
            hayMaterial = Textured("Textures/wheat_albedo", new Color(.86f, .80f, .60f), .18f, new Vector2(2f, 2f));
            waterMaterial = Plain(new Color(.13f, .25f, .29f), .95f);
            waterMaterial.SetFloat("_Metallic", .15f);
            hillMaterial = Textured("Textures/leafy_grass_albedo", Color.white, .05f, new Vector2(8f, 4f));
            wireMaterial = Plain(new Color(.16f, .16f, .17f), .5f);
        }

        private static Shader WindSoftShader()
        {
            var shader = Shader.Find("Custom/WindLitSoft");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            return shader;
        }

        private static Material PlainWind(Color color, float smoothness, float strength)
        {
            var material = new Material(WindSoftShader())
            {
                color = color
            };
            SetSmoothness(material, smoothness);
            if (material.HasProperty("_WindStrength")) material.SetFloat("_WindStrength", strength);
            return material;
        }

        private static Material Plain(Color color, float smoothness)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = color
            };
            SetSmoothness(material, smoothness);
            return material;
        }

        private static Material Textured(string resource, Color tint, float smoothness, Vector2 tiling)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = tint,
                enableInstancing = true,
                mainTexture = Resources.Load<Texture2D>(resource)
            };
            if (material.mainTexture == null)
                Debug.LogWarning("Missing Texture2D resource: " + resource);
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

        // ------------------------------------------------------------------ sky & light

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
            else
            {
                Debug.LogWarning("Panoramic sky unavailable: check the wheatfield_dawn texture import and Skybox/Panoramic shader.");
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.55f, .62f, .70f);
            RenderSettings.ambientEquatorColor = new Color(.80f, .74f, .62f);
            RenderSettings.ambientGroundColor = new Color(.30f, .25f, .17f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.84f, .79f, .70f);
            RenderSettings.fogDensity = .0011f;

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
            SunGlare.Create(worldRoot, -sunObject.transform.forward);
        }

        // ------------------------------------------------------------------ ground

        private void CreateGroundAndAccessRoad()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Meadow — continuous ground";
            ground.transform.SetParent(worldRoot, false);
            ground.transform.position = new Vector3(0f, -.04f, 80f);
            ground.transform.localScale = new Vector3(60f, 1f, 60f);
            ground.GetComponent<Renderer>().sharedMaterial = Textured("Textures/leafy_grass_albedo", Color.white, .05f, new Vector2(140f, 140f));
            // The east lane runs alongside even the fully expanded field, connecting
            // to a yard south of its open end. Keep all surfaces out of the crop bed.
            var road = CreateBox("Farm access road", new Vector3(27f, .01f, 150f), new Vector3(5f, .08f, 430f), roadMaterial, false);
            road.transform.SetParent(worldRoot, true);
            var apron = CreateBox("Farm work yard", new Vector3(0f, -.08f, -11f), new Vector3(50f, .16f, 22f), concreteMaterial, false);
            apron.transform.SetParent(worldRoot, true);
            var barnTrackMaterial = Textured("Textures/field_soil_albedo", Color.white, .08f, new Vector2(6f, 3f));
            var barnTrack = CreateBox("Barn access track", new Vector3(-35f, -.015f, 2.5f), new Vector3(20.2f, .07f, 11f), barnTrackMaterial, false);
            barnTrack.transform.SetParent(worldRoot, true);
            // A service lane wraps the barn to reach the grain bin without driving
            // through the building, field or harvest-unloading area.
            var serviceLane = CreateBox("Barn rear service lane", new Vector3(-47f, -.015f, 15f), new Vector3(6f, .07f, 26f), barnTrackMaterial, false);
            serviceLane.transform.SetParent(worldRoot, true);
            var binApproach = CreateBox("Grain bin approach", new Vector3(-42f, -.014f, 24f), new Vector3(10f, .07f, 5f), barnTrackMaterial, false);
            binApproach.transform.SetParent(worldRoot, true);
        }

        // ------------------------------------------------------------------ field

        private void CreateWheatField(long total, long remaining)
        {
            int bandsCount = Mathf.Min(MaxBands, BandsPerLevel * (1 + expansion));
            float length = bandsCount * BandDepth;
            plotRoot = new GameObject($"Wheat field — {total:N0} units");
            plotRoot.transform.SetParent(worldRoot, false);
            plotRoot.transform.position = new Vector3(-FieldWidth * .5f, 0f, 4f);
            var bands = new GameObject[bandsCount];
            var standingRoots = new GameObject[bandsCount];
            var stubbleRoots = new GameObject[bandsCount];
            var strips = new WheatStrip[bandsCount];
            for (int bandIndex = 0; bandIndex < bandsCount; bandIndex++)
            {
                // Fixed near-field density: more individual plants where the player
                // starts, bounded independently of the number of field expansions.
                int stalkCount = bandIndex < DenseBands ? NearStalksPerBand : StalksPerBand;
                var band = new GameObject($"Harvest strip {bandIndex + 1:00}");
                band.transform.SetParent(plotRoot.transform, false);
                band.transform.localPosition = new Vector3(0f, 0f, bandIndex * BandDepth);
                bands[bandIndex] = band;
                GameObject bed = null;
                if (wheatAlbedo != null)
                {
                    bed = GameObject.CreatePrimitive(PrimitiveType.Plane);
                    bed.name = "Tiled photoreal wheat base color";
                    bed.transform.SetParent(band.transform, false);
                    bed.transform.localPosition = new Vector3(FieldWidth * .5f, -.025f, BandDepth * .5f);
                    bed.transform.localScale = new Vector3(FieldWidth * .1f, 1f, BandDepth * .1f);
                    var bedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                    {
                        mainTexture = wheatAlbedo,
                        color = Color.white,
                        enableInstancing = true
                    };
                    bedMaterial.mainTextureScale = new Vector2(10f, 1f);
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

                var standing = new GameObject("Standing wheat");
                standing.transform.SetParent(band.transform, false);
                var stalkObject = new GameObject("Wheat stems");
                stalkObject.transform.SetParent(standing.transform, false);
                stalkObject.AddComponent<MeshFilter>().sharedMesh = BuildWheatMesh(false, bandIndex, stalkCount, FieldWidth, BandDepth);
                stalkObject.AddComponent<MeshRenderer>().sharedMaterial = wheatStalkMaterial;
                var headsObject = new GameObject("Wheat heads");
                headsObject.transform.SetParent(standing.transform, false);
                headsObject.AddComponent<MeshFilter>().sharedMesh = BuildWheatMesh(true, bandIndex, stalkCount, FieldWidth, BandDepth);
                headsObject.AddComponent<MeshRenderer>().sharedMaterial = wheatHeadMaterial;
                standingRoots[bandIndex] = standing;

                var cut = new GameObject("Cut stubble");
                cut.transform.SetParent(band.transform, false);
                cut.AddComponent<MeshFilter>().sharedMesh = BuildStubbleMesh(bandIndex);
                cut.AddComponent<MeshRenderer>().sharedMaterial = stubbleMaterial;
                cut.SetActive(false);
                stubbleRoots[bandIndex] = cut;

                var strip = band.AddComponent<WheatStrip>();
                strip.Initialize(
                    bandIndex, FieldWidth, BandDepth, stalkCount,
                    stalkObject.GetComponent<MeshFilter>(),
                    headsObject.GetComponent<MeshFilter>(),
                    bed != null ? bed.GetComponent<Renderer>() : null);
                strips[bandIndex] = strip;
            }

            CreateFieldFence(plotRoot.transform, bandsCount, length);

            var fieldCollider = plotRoot.AddComponent<BoxCollider>();
            fieldCollider.isTrigger = true;
            fieldCollider.center = new Vector3(FieldWidth * .5f, .8f, length * .5f);
            fieldCollider.size = new Vector3(FieldWidth, 2.4f, length);
            Wheat = plotRoot.AddComponent<WheatPatch>();
            Wheat.Configure(bands, standingRoots, stubbleRoots, strips, total, remaining, game.Save.bandStock);
        }

        /// <summary>Short cut straw left behind on a harvested strip.</summary>
        private static Mesh BuildStubbleMesh(int band)
        {
            const int count = 380;
            var vertices = new List<Vector3>(count * 4);
            var triangles = new List<int>(count * 6);
            var uvs = new List<Vector2>(count * 4);
            var random = new System.Random(60419 + band);
            for (int i = 0; i < count; i++)
            {
                float x = (float)random.NextDouble() * FieldWidth;
                float z = (float)random.NextDouble() * BandDepth;
                float yaw = (float)random.NextDouble() * Mathf.PI;
                float ca = Mathf.Cos(yaw);
                float sa = Mathf.Sin(yaw);
                float height = .07f + (float)random.NextDouble() * .09f;
                float halfWidth = .05f + (float)random.NextDouble() * .035f;
                Vector3 right = new Vector3(ca, 0f, sa) * halfWidth;
                Vector3 basePoint = new Vector3(x, .01f, z);
                AddTexturedQuad(vertices, triangles, uvs,
                    basePoint - right,
                    basePoint + right,
                    basePoint + right * .6f + Vector3.up * height,
                    basePoint - right * .6f + Vector3.up * height);
            }
            var mesh = new Mesh { indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void CreateFieldFence(Transform plot, int bandsCount, float length)
        {
            var fence = new GameObject("Field fence");
            fence.transform.SetParent(plot, false);
            int posts = bandsCount + 1;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side < 0 ? -.8f : FieldWidth + .8f;
                for (int i = 0; i < posts; i++)
                {
                    var post = CreateBox("Fence post", Vector3.zero, new Vector3(.14f, 1.05f, .14f), woodMaterial, false);
                    post.transform.SetParent(fence.transform, false);
                    post.transform.localPosition = new Vector3(x, .5f, i * BandDepth);
                }
                for (int rail = 0; rail < 2; rail++)
                {
                    var beam = CreateBox("Fence rail", Vector3.zero, new Vector3(.08f, .1f, length), woodMaterial, false);
                    beam.transform.SetParent(fence.transform, false);
                    beam.transform.localPosition = new Vector3(x, .48f + rail * .44f, length * .5f);
                }
            }
            for (int rail = 0; rail < 2; rail++)
            {
                var endBeam = CreateBox("Fence end rail", Vector3.zero, new Vector3(FieldWidth + 1.7f, .1f, .08f), woodMaterial, false);
                endBeam.transform.SetParent(fence.transform, false);
                endBeam.transform.localPosition = new Vector3(FieldWidth * .5f, .48f + rail * .44f, length + .8f);
            }
            for (int corner = 0; corner < 2; corner++)
            {
                var post = CreateBox("Fence corner post", Vector3.zero, new Vector3(.16f, 1.15f, .16f), woodMaterial, false);
                post.transform.SetParent(fence.transform, false);
                post.transform.localPosition = new Vector3(corner == 0 ? -.8f : FieldWidth + .8f, .55f, length + .8f);
            }
        }

        internal static Mesh BuildWheatMesh(bool heads, int band, int count, float width, float depth)
        {
            var vertices = new List<Vector3>(heads ? count * 20 : count * 8);
            var triangles = new List<int>(heads ? count * 30 : count * 12);
            bool texturedHeads = heads && Resources.Load<Texture2D>("Textures/wheat_head_albedo") != null;
            var uvs = texturedHeads ? new List<Vector2>(count * 20) : null;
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
                if (texturedHeads)
                {
                    // Three intersecting two-sided cards. Two zero-area quads keep
                    // WheatStrip's fixed twenty-vertices-per-stalk harvest contract.
                    for (int card = 0; card < 5; card++)
                    {
                        float angle = yaw + card * Mathf.PI / 3f;
                        float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                        float halfWidth = card < 3 ? .105f : 0f;
                        float bottom = height - .28f;
                        float top = card < 3 ? height + .06f : bottom;
                        AddTexturedQuad(vertices, triangles, uvs,
                            SpinY(new Vector3(x + lean * .6f - halfWidth, bottom, z), x, z, cos, sin),
                            SpinY(new Vector3(x + lean * .6f + halfWidth, bottom, z), x, z, cos, sin),
                            SpinY(new Vector3(x + lean + halfWidth, top, z), x, z, cos, sin),
                            SpinY(new Vector3(x + lean - halfWidth, top, z), x, z, cos, sin));
                    }
                }
                else if (heads)
                {
                    for (int grain = 0; grain < 5; grain++)
                    {
                        float gx = x + lean * grain * .22f;
                        float gy = height + .07f - grain * .12f;
                        float gz = z + (grain % 2 == 0 ? -.055f : .055f);
                        AddQuad(vertices, triangles,
                            SpinY(new Vector3(gx, gy - .10f, gz), x, z, ca, sa),
                            SpinY(new Vector3(gx + .032f, gy, gz), x, z, ca, sa),
                            SpinY(new Vector3(gx, gy + .10f, gz), x, z, ca, sa),
                            SpinY(new Vector3(gx - .032f, gy, gz), x, z, ca, sa));
                    }
                }
                else
                {
                    AddQuad(vertices, triangles,
                        SpinY(new Vector3(x, 0f, z), x, z, ca, sa),
                        SpinY(new Vector3(x + .025f, 0f, z), x, z, ca, sa),
                        SpinY(new Vector3(x + lean + .009f, height, z), x, z, ca, sa),
                        SpinY(new Vector3(x + lean - .009f, height, z), x, z, ca, sa));
                    AddQuad(vertices, triangles,
                        SpinY(new Vector3(x, 0f, z), x, z, ca, sa),
                        SpinY(new Vector3(x, 0f, z + .025f), x, z, ca, sa),
                        SpinY(new Vector3(x + lean, height, z + .009f), x, z, ca, sa),
                        SpinY(new Vector3(x + lean, height, z - .009f), x, z, ca, sa));
                }
            }
            var mesh = new Mesh { indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            if (texturedHeads) mesh.SetUVs(0, uvs);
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

        // ------------------------------------------------------------------ yard & machines

        // One parked grain cart replaces the four prototype processing boxes.
        // Processing remains an abstract off-site service in FarmGame.
        private void CreateProcessingYard()
        {
            var prefab = Resources.Load<GameObject>("Models/grain_cart");
            var albedo = Resources.Load<Texture2D>("Textures/grain_cart_albedo");
            if (prefab != null && albedo != null)
            {
                var cart = UnityEngine.Object.Instantiate(prefab, worldRoot, false);
                cart.name = "Tractor and grain cart (parked)";
                cart.transform.position = new Vector3(-2.3f, 0f, -13.2f);
                cart.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                var material = Textured("Textures/grain_cart_albedo", Color.white, .16f, Vector2.one);
                foreach (var renderer in cart.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
            }
            else Debug.LogWarning("Missing grain cart model or texture; service point remains available.");

            var root = new GameObject("Grain cart service point");
            root.transform.SetParent(worldRoot, false);
            root.transform.position = new Vector3(0f, 0f, -10.7f);
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 1.15f, 0f);
            collider.size = new Vector3(10.5f, 2.3f, 1.4f);
            root.AddComponent<FarmStation>().Configure(FarmStationKind.Intake, "Зерновоз");
            var zone = new GameObject("Grain cart combine unload zone");
            zone.transform.SetParent(root.transform, false);
            zone.transform.localPosition = new Vector3(0f, .4f, 3.6f);
            var zoneCollider = zone.AddComponent<BoxCollider>();
            zoneCollider.isTrigger = true;
            zoneCollider.size = new Vector3(7f, .7f, 6f);
            zone.AddComponent<UnloadZone>();
            CreateSign(root.transform, "Зерновоз [E]");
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

        private void CreateCombineHarvester()
        {
            var machine = new GameObject("Combine harvester — locked upgrade");
            machine.transform.SetParent(worldRoot, false);
            // Park beside the yard with the header facing the open field entrance.
            machine.transform.position = new Vector3(14f, 0f, -10f);
            machine.AddComponent<Rigidbody>();
            var vehicleCollider = machine.AddComponent<BoxCollider>();
            // Hull bottom lines up with the wheel contact plane so the body
            // settles onto the ground with the wheels touching, not hovering.
            vehicleCollider.center = new Vector3(0f, 1.93f, .4f);
            vehicleCollider.size = new Vector3(5.8f, 3.2f, 6.2f);
            var vehicle = machine.AddComponent<FarmVehicle>();
            game.RegisterCombine(machine);
            CreateVehiclePart(machine.transform, "Main chassis", new Vector3(0f, 1.55f, 0f), new Vector3(3.1f, 1.65f, 4.2f), yellowPaintMaterial);
            CreateVehiclePart(machine.transform, "Cab roof", new Vector3(0f, 3.85f, -.72f), new Vector3(2f, .16f, 1.9f), yellowPaintMaterial);
            CreateVehiclePart(machine.transform, "Front windshield", new Vector3(0f, 3.05f, .12f), new Vector3(1.68f, 1.35f, .06f), glassMaterial);
            CreateVehiclePart(machine.transform, "Rear windshield", new Vector3(0f, 3.05f, -1.62f), new Vector3(1.68f, 1.35f, .06f), glassMaterial);
            CreateVehiclePart(machine.transform, "Left cab window", new Vector3(-.92f, 3.05f, -.72f), new Vector3(.06f, 1.35f, 1.65f), glassMaterial);
            CreateVehiclePart(machine.transform, "Right cab window", new Vector3(.92f, 3.05f, -.72f), new Vector3(.06f, 1.35f, 1.65f), glassMaterial);
            CreateVehiclePart(machine.transform, "Cab dashboard", new Vector3(0f, 2.25f, -.05f), new Vector3(1.55f, .22f, .5f), steelMaterial);
            CreateVehiclePart(machine.transform, "Header cutter", new Vector3(0f, .62f, 3.2f), new Vector3(5.6f, .32f, .75f), steelMaterial);
            CreateVehiclePart(machine.transform, "Grain tank", new Vector3(0f, 2.6f, -1.1f), new Vector3(2.4f, .9f, 1.7f), yellowPaintMaterial);
            CreateVehiclePart(machine.transform, "Exhaust", new Vector3(1.1f, 3.4f, -.4f), new Vector3(.16f, 1f, .16f), steelMaterial);

            var rotor = new GameObject("Header reel rotor");
            rotor.transform.SetParent(machine.transform, false);
            rotor.transform.localPosition = new Vector3(0f, 1.15f, 3.62f);
            var reel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            reel.name = "Header reel";
            reel.transform.SetParent(rotor.transform, false);
            reel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            reel.transform.localScale = new Vector3(.5f, 2.6f, .5f);
            reel.GetComponent<Renderer>().sharedMaterial = steelMaterial;
            UnityEngine.Object.Destroy(reel.GetComponent<Collider>());
            for (int bar = 0; bar < 3; bar++)
            {
                var bat = CreateBox("Reel bat", Vector3.zero, new Vector3(5.1f, .07f, .07f), yellowPaintMaterial, false);
                bat.transform.SetParent(rotor.transform, false);
                float angle = bar * 120f * Mathf.Deg2Rad;
                bat.transform.localPosition = new Vector3(0f, Mathf.Cos(angle) * .34f, Mathf.Sin(angle) * .34f);
            }
            vehicle.Reel = rotor.transform;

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

        // ------------------------------------------------------------------ scenery

        private void CreateBarn()
        {
            var barn = new GameObject("Weathered red barn");
            barn.transform.SetParent(worldRoot, false);
            barn.transform.position = new Vector3(-36f, 0f, 13f);
            // Face the entrance and the initial player approach from the farmyard.
            barn.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var trim = Textured("Textures/wooden_rough_planks_albedo", new Color(.82f, .80f, .72f), .12f, Vector2.one);
            var dark = Plain(new Color(.10f, .11f, .10f), .12f);
            var foundation = Textured("Textures/barn_concrete_albedo", Color.white, .1f, new Vector2(4f, 1f));

            CreateVehiclePart(barn.transform, "Stone foundation", new Vector3(0f, .28f, 0f), new Vector3(14.2f, .56f, 10.2f), foundation);
            CreateVehiclePart(barn.transform, "Timber walls", new Vector3(0f, 4.25f, 0f), new Vector3(14f, 7.5f, 10f), barnSidingMaterial);
            // A single simple solid collision hull; this is an exterior, not an interior.
            var hull = barn.AddComponent<BoxCollider>();
            hull.center = new Vector3(0f, 4f, 0f);
            hull.size = new Vector3(14f, 8f, 10f);

            for (int side = -1; side <= 1; side += 2)
            {
                var panel = CreateBox("Corrugated roof slope", Vector3.zero, new Vector3(8.1f, .28f, 10.8f), roofMaterial, false);
                panel.transform.SetParent(barn.transform, false);
                panel.transform.localPosition = new Vector3(side * 3.7f, 9.65f, 0f);
                panel.transform.localRotation = Quaternion.Euler(0f, 0f, side * -24f);
                foreach (int end in new[] { -1, 1 })
                {
                    BarnBeam(barn.transform, "Gable fascia", new Vector3(0f, 11.4f, end * 5.38f),
                        new Vector3(side * 7.4f, 8.02f, end * 5.38f), .19f, trim);
                    CreateVehiclePart(barn.transform, "Corner timber", new Vector3(side * 6.93f, 4.25f, end * 5.04f), new Vector3(.23f, 7.5f, .18f), trim);
                }
                CreateVehiclePart(barn.transform, "Eave fascia", new Vector3(side * 7.42f, 8.02f, 0f), new Vector3(.18f, .24f, 10.9f), trim);
            }
            CreateVehiclePart(barn.transform, "Roof ridge cap", new Vector3(0f, 11.36f, 0f), new Vector3(.42f, .18f, 10.95f), roofMaterial);

            var gables = new GameObject("Wooden gables");
            gables.transform.SetParent(barn.transform, false);
            var mesh = new Mesh { name = "Barn exterior gables" };
            mesh.vertices = new[] {
                new Vector3(-7f, 8f, 5f), new Vector3(7f, 8f, 5f), new Vector3(0f, 11.3f, 5f),
                new Vector3(-7f, 8f, -5f), new Vector3(7f, 8f, -5f), new Vector3(0f, 11.3f, -5f)
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(.5f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(.5f, 1f) };
            // Counter-clockwise from outside: front faces +Z, rear faces -Z.
            mesh.triangles = new[] { 0, 1, 2, 3, 5, 4 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            gables.AddComponent<MeshFilter>().sharedMesh = mesh;
            gables.AddComponent<MeshRenderer>().sharedMaterial = barnSidingMaterial;

            // Double doors and loft give the facade a human scale; they are fixed shut.
            var doors = Textured("Textures/wooden_rough_planks_albedo", new Color(.56f, .35f, .29f), .13f, new Vector2(1f, 2f));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.03f;
                CreateVehiclePart(barn.transform, "Sliding barn door", new Vector3(x, 2.45f, 5.08f), new Vector3(2.02f, 4.35f, .14f), doors);
                CreateVehiclePart(barn.transform, "Door outer trim", new Vector3(side * 2.07f, 2.45f, 5.18f), new Vector3(.16f, 4.45f, .12f), trim);
                BarnBeam(barn.transform, "Door diagonal", new Vector3(x - .90f, .43f, 5.19f), new Vector3(x + .90f, 4.46f, 5.19f), .13f, trim);
                BarnBeam(barn.transform, "Door diagonal", new Vector3(x + .90f, .43f, 5.20f), new Vector3(x - .90f, 4.46f, 5.20f), .13f, trim);
            }
            CreateVehiclePart(barn.transform, "Door centre stile", new Vector3(0f, 2.45f, 5.19f), new Vector3(.12f, 4.4f, .12f), trim);
            CreateVehiclePart(barn.transform, "Door header", new Vector3(0f, 4.74f, 5.18f), new Vector3(4.35f, .18f, .12f), trim);
            CreateVehiclePart(barn.transform, "Sliding door track", new Vector3(0f, 5.05f, 5.22f), new Vector3(5.2f, .10f, .12f), steelMaterial);
            CreateVehiclePart(barn.transform, "Loft shadow", new Vector3(0f, 8.25f, 5.04f), new Vector3(1.65f, 1.42f, .09f), dark);
            CreateVehiclePart(barn.transform, "Loft sill", new Vector3(0f, 7.50f, 5.14f), new Vector3(1.95f, .14f, .15f), trim);
            CreateVehiclePart(barn.transform, "Loft top", new Vector3(0f, 9f, 5.14f), new Vector3(1.95f, .14f, .15f), trim);
            for (int side = -1; side <= 1; side += 2)
            {
                CreateVehiclePart(barn.transform, "Loft side", new Vector3(side * .9f, 8.25f, 5.14f), new Vector3(.14f, 1.6f, .15f), trim);
                CreateVehiclePart(barn.transform, "Facade window", new Vector3(side * 4.65f, 3.8f, 5.05f), new Vector3(1.18f, 1.55f, .08f), dark);
                CreateVehiclePart(barn.transform, "Window sill", new Vector3(side * 4.65f, 3.0f, 5.14f), new Vector3(1.4f, .13f, .14f), trim);
                CreateVehiclePart(barn.transform, "Window lintel", new Vector3(side * 4.65f, 4.6f, 5.14f), new Vector3(1.4f, .13f, .14f), trim);
                CreateVehiclePart(barn.transform, "Window upright", new Vector3(side * 4.65f, 3.8f, 5.14f), new Vector3(.09f, 1.55f, .14f), trim);
                CreateVehiclePart(barn.transform, "Window crossbar", new Vector3(side * 4.65f, 3.8f, 5.14f), new Vector3(1.2f, .09f, .14f), trim);
            }
        }

        // Rectangular trim aligned between points in the parent's local space.
        private void BarnBeam(Transform parent, string name, Vector3 from, Vector3 to, float thickness, Material material)
        {
            var beam = CreateBox(name, Vector3.zero, new Vector3(thickness, Vector3.Distance(from, to), thickness), material, false);
            beam.transform.SetParent(parent, false);
            beam.transform.localPosition = (from + to) * .5f;
            beam.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
        }

        // Farm landmark only: no processing logic or square factory building.
        private void CreateFarmSilo()
        {
            var root = new GameObject("Galvanized farm grain bin");
            root.transform.SetParent(worldRoot, false);
            root.transform.position = new Vector3(-36f, 0f, 28f);
            var bin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bin.name = "Corrugated steel bin";
            bin.transform.SetParent(root.transform, false);
            bin.transform.localPosition = new Vector3(0f, 4.4f, 0f);
            bin.transform.localScale = new Vector3(4.4f, 4.4f, 4.4f);
            bin.GetComponent<Renderer>().sharedMaterial = steelMaterial;
            var roofObject = new GameObject("Conical bin roof");
            roofObject.transform.SetParent(root.transform, false);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uvs = new List<Vector2>();
            const int sides = 32;
            // Per-face vertices keep the texture aligned and allow a faceted roof.
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2f * Mathf.PI / sides;
                float b = (i + 1) * 2f * Mathf.PI / sides;
                int first = vertices.Count;
                vertices.Add(new Vector3(Mathf.Cos(a) * 2.35f, 8.8f, Mathf.Sin(a) * 2.35f));
                vertices.Add(new Vector3(0f, 10.65f, 0f));
                vertices.Add(new Vector3(Mathf.Cos(b) * 2.35f, 8.8f, Mathf.Sin(b) * 2.35f));
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(.5f, 1f)); uvs.Add(new Vector2(1f, 0f));
                triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
            }
            var roof = new Mesh { name = "Grain bin roof" };
            roof.SetVertices(vertices); roof.SetTriangles(triangles, 0); roof.SetUVs(0, uvs);
            roof.RecalculateNormals(); roof.RecalculateBounds();
            roofObject.AddComponent<MeshFilter>().sharedMesh = roof;
            roofObject.AddComponent<MeshRenderer>().sharedMaterial = roofMaterial;
            // Ladder components are visual only; the bin cylinder keeps its collider.
            for (int side = -1; side <= 1; side += 2)
                CreateVehiclePart(root.transform, "Ladder rail", new Vector3(side * .34f, 4.4f, 2.24f), new Vector3(.07f, 8.7f, .07f), steelMaterial);
            for (int rung = 0; rung < 20; rung++)
                CreateVehiclePart(root.transform, "Ladder rung", new Vector3(0f, .4f + rung * .42f, 2.27f), new Vector3(.72f, .045f, .055f), steelMaterial);
        }

        // Poly Haven CC0 scans, converted to OBJ for Unity's built-in model importer.
        // Shared materials and a small fixed number of instances keep the cost bounded.
        private void CreateScannedRocks()
        {
            string[] names = { "rock_07", "rock_09" };
            Vector3[] positions = {
                new Vector3(-49f, 0f, -11f), new Vector3(-48f, 0f, 40f),
                new Vector3(38f, 0f, -20f), new Vector3(43f, 0f, 17f),
                new Vector3(-49f, 0f, 65f), new Vector3(39f, 0f, 76f)
            };
            for (int type = 0; type < names.Length; type++)
            {
                var prefab = Resources.Load<GameObject>("Models/" + names[type]);
                if (prefab == null)
                {
                    Debug.LogWarning("Missing scanned model: " + names[type]);
                    continue;
                }
                var material = Textured("Textures/" + names[type] + "_albedo", Color.white, .12f, Vector2.one);
                for (int i = type; i < positions.Length; i += names.Length)
                {
                    var rock = UnityEngine.Object.Instantiate(prefab, worldRoot);
                    rock.name = "Poly Haven " + names[type];
                    rock.transform.position = positions[i];
                    rock.transform.rotation = Quaternion.Euler(0f, i * 71f, 0f);
                    rock.transform.localScale = Vector3.one * (type == 0 ? 4f : 8f);
                    foreach (var renderer in rock.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
                }
            }
        }

        // Photo-scanned CC0 props. Texture channels
        // are converted from glTF ARM to URP metallic/occlusion/smoothness on disk.
        private void CreateScannedFarmProps()
        {
            PlaceScannedProp("tool_cart", new Vector3(-40f, 0f, 5f), 25f, 1f);
            PlaceScannedProp("barrel_03", new Vector3(-17.6f, 0f, -6.2f), 28f, 1f);
            PlaceScannedProp("barrel_03", new Vector3(-16.6f, 0f, -6.6f), 165f, .95f);
            PlaceScannedProp("tree_stump_01", new Vector3(44f, 0f, -27f), 60f, 1f);
            PlaceScannedProp("tree_stump_01", new Vector3(-54f, 0f, 5f), 165f, .8f);
        }

        private void PlaceScannedProp(string name, Vector3 position, float angle, float scale)
        {
            var prefab = Resources.Load<GameObject>("Models/" + name);
            if (prefab == null)
            {
                Debug.LogWarning("Missing scanned model: " + name);
                return;
            }
            var material = Textured("Textures/" + name + "_albedo", Color.white, 1f, Vector2.one);
            var mask = Resources.Load<Texture2D>("Textures/" + name + "_mask");
            if (mask != null)
            {
                material.SetTexture("_MetallicGlossMap", mask);
                material.SetTexture("_OcclusionMap", mask);
                material.SetFloat("_Metallic", 1f);
                material.SetFloat("_Smoothness", 1f);
                material.SetFloat("_OcclusionStrength", 1f);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.EnableKeyword("_OCCLUSIONMAP");
            }
            else Debug.LogWarning("Missing PBR mask: " + name);
            var instance = UnityEngine.Object.Instantiate(prefab, worldRoot);
            instance.name = "Poly Haven " + name;
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.Euler(0f, angle, 0f);
            instance.transform.localScale = Vector3.one * scale;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
        }

        private void CreateTrees()
        {
            var random = new System.Random(30177);
            var greens = new[] { canopyA, canopyB, canopyC };
            var spots = new List<Vector3>();
            for (float z = -26f; z < 270f; z += 26f)
            {
                float x = 34f + (float)random.NextDouble() * 10f;
                float zz = z + (float)random.NextDouble() * 8f;
                if (!IsBuiltArea(x, zz)) spots.Add(new Vector3(x, 0f, zz));
            }
            for (float z = -16f; z < 210f; z += 27f)
            {
                float x = -30f - (float)random.NextDouble() * 12f;
                float zz = z + (float)random.NextDouble() * 8f;
                if (IsBuiltArea(x, zz)) continue;
                spots.Add(new Vector3(x, 0f, zz));
            }
            for (float x = -48f; x <= 48f; x += 16f)
            {
                float xx = x + (float)random.NextDouble() * 6f;
                float zz = -32f - (float)random.NextDouble() * 12f;
                if (IsBuiltArea(xx, zz)) continue;
                spots.Add(new Vector3(xx, 0f, zz));
            }
            // Limit full-mesh trees pending a target-hardware profile. Keep the
            // procedural fallback if the FBX, prefab, or its textures fail to import.
            var treePrefab = Resources.Load<GameObject>("TreePack/yard_tree_1");
            var alternateTreePrefab = Resources.Load<GameObject>("TreePack/yard_tree_2");
            var treeMaterials = CreateImportedTreeMaterials();
            int detailedCount = 0;
            foreach (var spot in spots)
            {
                float scale = .8f + (float)random.NextDouble() * .6f;
                var leafA = greens[random.Next(greens.Length)];
                var leafB = greens[random.Next(greens.Length)];
                bool nearYard = spot.z > -48f && spot.z < 60f;
                var selectedTree = detailedCount % 2 == 1 && alternateTreePrefab != null ? alternateTreePrefab : treePrefab;
                if (nearYard && detailedCount < 12 && selectedTree != null && treeMaterials != null &&
                    TryCreateImportedTree(selectedTree, treeMaterials, spot, scale, (float)random.NextDouble() * 360f))
                {
                    detailedCount++;
                }
                else CreateTree(spot, scale, leafA, leafB, random);
            }
        }

        private static Dictionary<string, Material> CreateImportedTreeMaterials()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            var textures = new Texture2D[6];
            for (int i = 0; i < 6; i++)
            {
                string key = i == 5 ? "trunk-01-1" : "branch-" + (i + 1).ToString("00") + "-1";
                textures[i] = Resources.Load<Texture2D>("TreePack/" + key + "_baseColor");
                if (textures[i] == null)
                {
                    Debug.LogWarning("Missing tree texture: " + key);
                    return null;
                }
            }
            var materials = new Dictionary<string, Material>();
            for (int i = 0; i < textures.Length; i++)
            {
                string key = i == 5 ? "trunk-01-1" : "branch-" + (i + 1).ToString("00") + "-1";
                var material = new Material(shader) { name = "Shapespark URP " + key, mainTexture = textures[i], color = Color.white, enableInstancing = true };
                SetSmoothness(material, .1f);
                if (i != 5)
                {
                    material.SetFloat("_AlphaClip", 1f);
                    material.SetFloat("_Cutoff", .45f);
                    material.SetFloat("_Cull", (float)CullMode.Off);
                    material.EnableKeyword("_ALPHATEST_ON");
                    material.SetOverrideTag("RenderType", "TransparentCutout");
                    material.renderQueue = (int)RenderQueue.AlphaTest;
                }
                materials.Add(key, material);
            }
            return materials;
        }

        private bool TryCreateImportedTree(GameObject prefab, Dictionary<string, Material> materials, Vector3 position, float scale, float yaw)
        {
            var tree = UnityEngine.Object.Instantiate(prefab, worldRoot, false);
            tree.name = "Shapespark tree";
            tree.transform.position = position;
            tree.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * prefab.transform.localRotation;
            var renderers = tree.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                UnityEngine.Object.Destroy(tree);
                return false;
            }
            foreach (var renderer in renderers)
            {
                var original = renderer.sharedMaterial;
                if (original == null || !materials.ContainsKey(original.name))
                {
                    Debug.LogWarning("Unexpected material in imported tree; using fallback.");
                    UnityEngine.Object.Destroy(tree);
                    return false;
                }
                renderer.sharedMaterial = materials[original.name];
            }
            // The imported asset has a non-zero origin. Normalize its world-space
            // bounds to a sensible height and settle it on the ground.
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            if (bounds.size.y < .05f || bounds.size.y > 10000f)
            {
                UnityEngine.Object.Destroy(tree);
                return false;
            }
            tree.transform.localScale *= 5f * scale / bounds.size.y;
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            tree.transform.position += new Vector3(position.x - bounds.center.x, position.y - bounds.min.y, position.z - bounds.center.z);
            var animator = tree.GetComponent<Animator>();
            if (animator != null) animator.enabled = false;
            return true;
        }

        private void CreateTree(Vector3 position, float scale, Material leafA, Material leafB, System.Random random)
        {
            var tree = new GameObject("Tree");
            tree.transform.SetParent(worldRoot, false);
            tree.transform.position = position;
            tree.transform.localScale = Vector3.one * scale;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            trunk.transform.localScale = new Vector3(.42f, 1.5f, .42f);
            trunk.GetComponent<Renderer>().sharedMaterial = barkMaterial;
            UnityEngine.Object.Destroy(trunk.GetComponent<Collider>());

            for (int i = 0; i < 3; i++)
            {
                var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.name = "Canopy";
                crown.transform.SetParent(tree.transform, false);
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float spread = i == 0 ? 0f : .8f + (float)random.NextDouble() * .7f;
                crown.transform.localPosition = new Vector3(Mathf.Cos(angle) * spread, 3.3f + (i == 0 ? .5f : (float)random.NextDouble() * .7f), Mathf.Sin(angle) * spread);
                float size = i == 0 ? 3.1f : 2.1f + (float)random.NextDouble() * .9f;
                crown.transform.localScale = new Vector3(size, size * .82f, size);
                crown.GetComponent<Renderer>().sharedMaterial = i == 1 ? leafB : leafA;
                UnityEngine.Object.Destroy(crown.GetComponent<Collider>());
            }
        }

        private void CreateHayAndCrates()
        {
            var bales = new[]
            {
                new Vector3(-41.6f, .62f, 2.5f),
                new Vector3(-39.5f, .62f, 1f),
                new Vector3(-42f, .62f, -.4f)
            };
            foreach (var p in bales)
            {
                var bale = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                bale.name = "Round hay bale";
                bale.transform.SetParent(worldRoot, false);
                bale.transform.position = p;
                bale.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                bale.transform.localScale = new Vector3(1.24f, .85f, 1.24f);
                bale.GetComponent<Renderer>().sharedMaterial = hayMaterial;
                UnityEngine.Object.Destroy(bale.GetComponent<Collider>());
            }
            CreateBox("Supply crate A", new Vector3(-13f, .45f, -6.6f), new Vector3(.9f, .9f, .9f), woodMaterial, false).transform.SetParent(worldRoot, true);
            CreateBox("Supply crate B", new Vector3(-12.1f, .42f, -5.7f), new Vector3(.84f, .84f, .84f), woodMaterial, false).transform.SetParent(worldRoot, true);
        }

        private void CreatePowerLines()
        {
            float[] poles = { -12f, 26f, 64f, 102f, 140f };
            for (int i = 0; i < poles.Length; i++)
            {
                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "Power pole";
                pole.transform.SetParent(worldRoot, false);
                pole.transform.position = new Vector3(31.5f, 3f, poles[i]);
                pole.transform.localScale = new Vector3(.24f, 3f, .24f);
                pole.GetComponent<Renderer>().sharedMaterial = woodMaterial;
                UnityEngine.Object.Destroy(pole.GetComponent<Collider>());
                var cross = CreateBox("Pole crossbar", new Vector3(31.5f, 5.6f, poles[i]), new Vector3(1.9f, .14f, .14f), woodMaterial, false);
                cross.transform.SetParent(worldRoot, true);
                if (i + 1 < poles.Length)
                {
                    float mid = (poles[i] + poles[i + 1]) * .5f;
                    float span = poles[i + 1] - poles[i];
                    for (int w = -1; w <= 1; w += 2)
                    {
                        var wire = CreateBox("Power wire", new Vector3(31.5f + w * .5f, 5.45f, mid), new Vector3(.04f, .04f, span), wireMaterial, false);
                        wire.transform.SetParent(worldRoot, true);
                    }
                }
            }
        }

        private void CreatePond()
        {
            var shore = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shore.name = "Pond shore";
            shore.transform.SetParent(worldRoot, false);
            shore.transform.position = new Vector3(40f, -.05f, 2f);
            shore.transform.localScale = new Vector3(15.4f, .05f, 11.4f);
            shore.GetComponent<Renderer>().sharedMaterial = soilMaterial;
            UnityEngine.Object.Destroy(shore.GetComponent<Collider>());
            var water = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            water.name = "Farm pond";
            water.transform.SetParent(worldRoot, false);
            water.transform.position = new Vector3(40f, -.015f, 2f);
            water.transform.localScale = new Vector3(13.6f, .06f, 9.6f);
            water.GetComponent<Renderer>().sharedMaterial = waterMaterial;
            UnityEngine.Object.Destroy(water.GetComponent<Collider>());
            water.AddComponent<WaterShimmer>();
        }

        private void CreateHills()
        {
            float[] angles = { 20f, 75f, 130f, 200f, 255f, 320f };
            var random = new System.Random(90210);
            foreach (float angle in angles)
            {
                float rad = angle * Mathf.Deg2Rad;
                float distance = 300f + (float)random.NextDouble() * 90f;
                var hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hill.name = "Distant hill";
                hill.transform.SetParent(worldRoot, false);
                hill.transform.position = new Vector3(Mathf.Cos(rad) * distance, 0f, Mathf.Sin(rad) * distance + 40f);
                float width = 180f + (float)random.NextDouble() * 140f;
                float height = 64f + (float)random.NextDouble() * 30f;
                hill.transform.localScale = new Vector3(width, height, width * (.8f + (float)random.NextDouble() * .4f));
                hill.GetComponent<Renderer>().sharedMaterial = hillMaterial;
                UnityEngine.Object.Destroy(hill.GetComponent<Collider>());
            }
        }

        private void CreateClouds()
        {
            var texture = BuildCloudTexture();
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);

            var root = new GameObject("Drifting clouds");
            root.transform.SetParent(worldRoot, false);
            var random = new System.Random(5511);
            int count = 12;
            var transforms = new Transform[count];
            var speeds = new float[count];
            for (int i = 0; i < count; i++)
            {
                var cloud = GameObject.CreatePrimitive(PrimitiveType.Plane);
                cloud.name = "Cloud " + (i + 1);
                cloud.transform.SetParent(root.transform, false);
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float radius = 90f + (float)random.NextDouble() * 230f;
                cloud.transform.position = new Vector3(Mathf.Cos(angle) * radius, 66f + (float)random.NextDouble() * 46f, Mathf.Sin(angle) * radius + 40f);
                cloud.transform.localScale = new Vector3(6f + (float)random.NextDouble() * 9f, 1f, 3.4f + (float)random.NextDouble() * 5f);
                cloud.transform.Rotate(0f, (float)random.NextDouble() * 360f, 0f);
                cloud.GetComponent<Renderer>().sharedMaterial = material;
                UnityEngine.Object.Destroy(cloud.GetComponent<Collider>());
                transforms[i] = cloud.transform;
                speeds[i] = .5f + (float)random.NextDouble() * .9f;
            }
            var drift = root.AddComponent<CloudField>();
            drift.Initialize(transforms, speeds);
        }

        private static Texture2D BuildCloudTexture()
        {
            const int width = 256;
            const int height = 128;
            var random = new System.Random(7717);
            const int blobs = 26;
            var cx = new float[blobs];
            var cy = new float[blobs];
            var cr = new float[blobs];
            for (int i = 0; i < blobs; i++)
            {
                cx[i] = random.Next(46, 210);
                cy[i] = random.Next(34, 94);
                cr[i] = random.Next(14, 40);
            }
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float density = 0f;
                    for (int i = 0; i < blobs; i++)
                    {
                        float dx = (x - cx[i]) / cr[i];
                        float dy = (y - cy[i]) / (cr[i] * .62f);
                        float d = dx * dx + dy * dy;
                        if (d < 1f) density += (1f - d) * (1f - d);
                    }
                    float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(density * .35f)) * .55f;
                    pixels[y * width + x] = new Color32(255, 252, 246, (byte)(alpha * 255f));
                }
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private void CreateGrass()
        {
            var texture = GrassTexture();
            var material = new Material(WindSoftShader());
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", .35f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.SetFloat("_Cull", (float)CullMode.Off);
            SetSmoothness(material, .12f);
            if (material.HasProperty("_WindStrength")) material.SetFloat("_WindStrength", .55f);

            var random = new System.Random(20261);
            var tufts = new List<Vector3>();
            int attempts = 0;
            while (tufts.Count < 2400 && attempts < 16000)
            {
                attempts++;
                float x = -75f + (float)random.NextDouble() * 150f;
                float z = -50f + (float)random.NextDouble() * 360f;
                if (IsBuiltArea(x, z)) continue;
                tufts.Add(new Vector3(x, 0f, z));
            }

            var vertices = new List<Vector3>(tufts.Count * 8);
            var triangles = new List<int>(tufts.Count * 12);
            var uvs = new List<Vector2>(tufts.Count * 8);
            foreach (var tuft in tufts)
            {
                float yaw = (float)random.NextDouble() * Mathf.PI;
                float ca = Mathf.Cos(yaw);
                float sa = Mathf.Sin(yaw);
                float height = .34f + (float)random.NextDouble() * .34f;
                float halfWidth = .17f + (float)random.NextDouble() * .12f;
                var directions = new[]
                {
                    new Vector3(ca, 0f, sa),
                    new Vector3(-sa, 0f, ca)
                };
                for (int quad = 0; quad < 2; quad++)
                {
                    Vector3 right = directions[quad] * halfWidth;
                    Vector3 a = tuft - right;
                    Vector3 b = tuft + right;
                    Vector3 c = tuft + right * .55f + Vector3.up * height;
                    Vector3 d = tuft - right * .55f + Vector3.up * height;
                    AddTexturedQuad(vertices, triangles, uvs, a, b, c, d);
                }
            }
            var mesh = new Mesh { indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var grassObject = new GameObject("Meadow grass tufts");
            grassObject.transform.SetParent(worldRoot, false);
            grassObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            grassObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static bool IsBarnArea(float x, float z) =>
            x > -51f && x < -24f && z > -4f && z < 33f;

        private static bool IsBuiltArea(float x, float z)
        {
            if (x > -24f && x < 24f && z > 3.5f && z < 380f) return true;   // wheat field, all sizes
            if (x > -26f && x < 26f && z > -23f && z < 1f) return true;     // yard
            if (x > 24f && x < 31f && z > -66f && z < 366f) return true;    // east lane
            if (IsBarnArea(x, z)) return true;                                 // barn, bin and track
            float pondDx = (x - 40f) / 9f;
            float pondDz = (z - 2f) / 7f;
            if (pondDx * pondDx + pondDz * pondDz < 1f) return true;        // pond
            return false;
        }

        private static Texture2D grassTextureCache;

        private static Texture2D GrassTexture() =>
            grassTextureCache != null ? grassTextureCache : (grassTextureCache = BuildGrassTexture());

        private static Texture2D BuildGrassTexture()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            var clear = new Color32[size * size];
            texture.SetPixels32(clear);
            var random = new System.Random(4242);
            for (int blade = 0; blade < 70; blade++)
            {
                int x0 = random.Next(4, size - 5);
                int h = random.Next(48, 122);
                float bend = random.Next(-22, 23);
                byte green = (byte)random.Next(84, 150);
                var color = new Color32((byte)random.Next(38, 66), green, (byte)random.Next(26, 48), 255);
                for (int y = 0; y < h; y++)
                {
                    float t = y / (float)(h - 1);
                    int x = Mathf.RoundToInt(x0 + bend * t * t);
                    int yy = y;
                    if (x >= 0 && x < size)
                    {
                        texture.SetPixel(x, yy, color);
                        if (x + 1 < size && t < .8f) texture.SetPixel(x + 1, yy, color);
                    }
                }

                // A share of the blades carry a small meadow blossom at the tip.
                if (blade % 7 == 3)
                {
                    bool white = (blade / 7) % 2 == 0;
                    var petal = white
                        ? new Color32(246, 244, 230, 255)
                        : new Color32(250, 224, 110, 255);
                    int tipX = Mathf.RoundToInt(x0 + bend);
                    int tipY = Mathf.Clamp(h - 2, 1, size - 2);
                    for (int dx = -2; dx <= 2; dx++)
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        if (dx * dx + dy * dy > 5) continue;
                        int px = tipX + dx;
                        int py = tipY + dy;
                        if (px >= 0 && px < size && py >= 0 && py < size)
                            texture.SetPixel(px, py, petal);
                    }
                }
            }
            texture.Apply(false, false);
            return texture;
        }

        private static void AddTexturedQuad(List<Vector3> vertices, List<int> triangles, List<Vector2> uvs, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, 1f));
            uvs.Add(new Vector2(0f, 1f));
            triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
            triangles.Add(start); triangles.Add(start + 3); triangles.Add(start + 2);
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
