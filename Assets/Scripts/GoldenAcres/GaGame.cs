using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OrchardShift
{
    /// <summary>
    /// Golden Acres bootstrap: assembles the farm exactly like createFarm()
    /// in farm_html/src/farm/world.ts, then drives it from a first-person
    /// player (pointer-lock look, WASD walk, proximity + crosshair gaze
    /// interactions standing in for the prototype's orbit click-volumes).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class GaGame : MonoBehaviour
    {
        private sealed class Particle
        {
            public Vector3 At;
            public Vector3 Vel;
            public float Age;
            public float Life;
            public float Radius;
            public uint ColorHex;
            public bool Apple;
        }

        private sealed class GazePoint
        {
            public GaLandmark Id;
            public Func<Vector3> Point;
            public float Range;
            public float CosLimit;
        }

        private const string SaveKey = "golden-acres-field-v2";

        // Toast copy from farm_html/src/App.tsx.
        private static readonly Dictionary<GaLandmark, string> Alternates = new Dictionary<GaLandmark, string>
        {
            { GaLandmark.House, "Farmhouse lights are off." },
            { GaLandmark.Windmill, "The windmill is resting." },
            { GaLandmark.Barn, "The barn doors are open." },
            { GaLandmark.Tractor, "The tractor is on its way." },
            { GaLandmark.Gate, "The pasture gate is open." },
            { GaLandmark.Shed, "The shed lantern is lit." },
        };

        private static readonly Dictionary<GaLandmark, string> Defaults = new Dictionary<GaLandmark, string>
        {
            { GaLandmark.House, "The farmhouse lights are on." },
            { GaLandmark.Windmill, "The windmill is turning again." },
            { GaLandmark.Barn, "The barn doors are closed." },
            { GaLandmark.Tractor, "The tractor is parked." },
            { GaLandmark.Gate, "The pasture gate is closed." },
            { GaLandmark.Shed, "The shed lantern is off." },
            { GaLandmark.Orchard, "A few apples fell from the tree." },
            { GaLandmark.Trough, "Ripples spread across the trough." },
            { GaLandmark.Hay, "You rolled a hay bale." },
            { GaLandmark.Balloon, "The balloon rises on the breeze." },
        };

        private static readonly Color WarmBase = new Color(1f, 0xa9 / 255f, 0x5e / 255f, 1f);
        private static readonly Color LampBase = new Color(1f, 0x9a / 255f, 0x35 / 255f, 1f);

        private GaArtTextures art;
        private GaHud hud;
        private GaPlayer player;
        private GaSound sound;
        private GaField field;
        private GaMapArt mapArt;
        private RectTransform canvasRect;

        private GaHouse house;
        private GaBarn barn;
        private GaWindmill windmill;
        private GaShed shed;
        private GaTractor tractor;
        private GaHay hay;
        private GaTrough trough;
        private GameObject gate;
        private GameObject balloon;
        private GameObject orchard;
        private GameObject sky;
        private GameObject tractorShadow;
        private GaCollider tractorCollider;
        private GaCombine combine;
        private GameObject combineShadow;
        private GaCollider combineCollider;

        // Grain economy + driving state
        private int grain;
        private readonly int[] tiers = new int[4]; // boots, arm, sickle, basket
        private bool tractorOwned;
        private bool combineOwned;
        private GaLandmark? driving;
        private float driveSpeed;
        private float driveYaw;
        private float camOrbitYaw;
        private float camOrbitPitch = 0.34f;
        private float lastGrainSaveAt = -10f;
        private float lastChimeAt = -10f;
        private GaCatmullRom tractorTrack;

        private readonly Dictionary<GaLandmark, bool> flags = new Dictionary<GaLandmark, bool>();
        private GaLandmark? selected;
        private bool harvestMode;
        private bool started;
        private bool photo;
        private bool muted = true;

        private float time;
        private float spin = 0.44f;
        private float barnAngle = -0.16f;
        private float gateAngle;
        private float houseLightI = 0.67f;
        private float porchI = 2.1f;
        private float shedI = 0.03f;
        private float hayAngle;
        private float hayTurn;
        private float hayRollBaseY;
        private float hayRollBaseZ;
        private float splashT = -10f;
        private float shakeT = -10f;
        private float waveT = -10f;
        private float traveled;
        private float tractorYawRad = -0.24f;

        private Vector3 spawnPos;
        private float spawnYaw = Mathf.PI;
        private float spawnPitch = -0.03f;

        private readonly List<Particle> particles = new List<Particle>();
        private readonly GaRandom rng = new GaRandom(394u);
        private ParticleSystem dustSystem;
        private ParticleSystem.Particle[] dustParticles;
        private readonly List<Vector4> dustSeeds = new List<Vector4>(); // x,y,z,phase
        private readonly List<GameObject> debrisPool = new List<GameObject>();
        private readonly Dictionary<uint, Material> debrisMaterials = new Dictionary<uint, Material>();

        private readonly List<GazePoint> gazePoints = new List<GazePoint>();
        private readonly Dictionary<GaLandmark, Vector3> markerPoints = new Dictionary<GaLandmark, Vector3>();
        private GaLandmark? hovered;
        private int pullTile = -1;
        private bool fieldTraveling;
        private GameObject handRoot;
        private Transform[] fingerBases;
        private Transform[] fingerTips;
        private Transform thumbBase;
        private Transform thumbTip;
        private float handCurl = 0.25f;
        private float grainCredit;
        private bool hintedFirstTile;
        private bool hintedAffordable;
        private float lastRustleAt = -10f;
        private string lastHint = "";
        private string lastPrompt = "";
        private bool lastCrosshairVisible;
        private bool lastCrosshairActive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindAnyObjectByType<GaGame>() == null)
            {
                var go = new GameObject("Golden Acres");
                go.AddComponent<GaGame>();
            }
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }
        }

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static float Damp(float a, float b, float lambda, float dt) => Mathf.Lerp(a, b, 1f - Mathf.Exp(-lambda * dt));
        private static float Deg(float rad) => rad * Mathf.Rad2Deg;
        private static Color HexColor(uint hex) => new Color(
            ((hex >> 16) & 0xFF) / 255f, ((hex >> 8) & 0xFF) / 255f, (hex & 0xFF) / 255f, 1f);

        private void Awake()
        {
            var scene = transform;

            art = GaArtTextures.Load();
            var mats = new GaMaterials();

            sky = GaWorldBuilder.BuildSky(scene, art.Valley);
            GaWorldBuilder.BuildGround(scene);

            byte[] restored = LoadHarvested();
            field = GaField.Build(scene, art.Wheat, restored);
            field.OnEarStart = point =>
            {
                if (time - lastRustleAt > 0.07f)
                {
                    lastRustleAt = time;
                    if (sound != null) sound.Rustle();
                }
            };
            field.OnEarPulled = point =>
            {
                StrawBurstAt(point, 7);
                grainCredit += 1f + 0.5f * tiers[3];
                int whole = Mathf.FloorToInt(grainCredit);
                if (whole > 0)
                {
                    grain += whole;
                    grainCredit -= whole;
                }
                if (time - lastGrainSaveAt > 1.5f)
                {
                    lastGrainSaveAt = time;
                    SaveHarvested();
                    SaveGrain();
                }
                if (!hintedAffordable && grain >= 150)
                {
                    hintedAffordable = true;
                    Notify("Enough grain for Swift Boots!", "Spend grain at the Tool Shed workbench.", true);
                }
                UpdateProgress();
            };
            field.OnTileComplete = tile => OnTileHarvested(tile);
            LoadGrain();
            GaVegetation.MakeGrass(scene);

            house = GaStructures.MakeHouse(scene, mats);
            windmill = GaStructures.MakeWindmill(scene, mats);
            barn = GaStructures.MakeBarn(scene, mats);
            GaStructures.MakeSilo(scene, mats);
            tractor = GaProps.MakeTractor(scene, mats);
            combine = GaVehicles.MakeCombine(scene, mats);
            hay = GaProps.MakeHay(scene, mats);
            shed = GaStructures.MakeShed(scene, mats);
            balloon = GaProps.MakeBalloon(scene, mats);
            gate = GaProps.MakeFences(scene, mats);
            trough = GaProps.MakeTrough(scene, mats);
            orchard = GaVegetation.MakeTrees(scene, mats, art.Canopy, art.Shadow);
            GaStructures.MakeBarnyardDetails(scene, mats);
            GaProps.MakeFlowers(scene, mats);

            SoftShadows(scene);
            BuildLights();
            BuildDust(scene);
            BuildDebrisPool(scene);
            BuildTractorTrack();

            // Player (GaPlayer.Awake creates the camera).
            var playerGo = new GameObject("Player");
            playerGo.transform.SetParent(scene, false);
            player = playerGo.AddComponent<GaPlayer>();
            spawnPos = V(0f, GaData.TerrainY(0f, 40f), 40f);
            player.Teleport(spawnPos, spawnYaw, spawnPitch);
            BuildHand(player.Cam.transform);
            ApplyUpgrades();
            RegisterColliders();

            hayRollBaseY = hay.Roll.transform.localEulerAngles.y;
            hayRollBaseZ = hay.Roll.transform.position.z;

            // HUD + sound.
            mapArt = new GaMapArt();
            var dmFont = Resources.Load<Font>("Fonts/DM_Sans");
            var serifFont = Resources.Load<Font>("Fonts/Fraunces");
            hud = GaHud.Build(scene, mapArt, dmFont, serifFont);
            canvasRect = (RectTransform)hud.transform;
            sound = GaSound.Install(scene);
            sound.SetMuted(true);
            hud.SetSoundPressed(false);
            hud.SetFullscreenPressed(Screen.fullScreen);
            WireHudCallbacks();

            BuildGazePoints();
            BuildMarkerPoints();
            RefreshMapPlots(true);
            UpdateProgress();
            hud.SetHint(DefaultHint());
            hud.SetCrosshair(false, false);
            tractorCollider.Center = tractor.Root.transform.position;
            if (combineCollider != null) combineCollider.Center = combine.Root.transform.position;
        }

        private void SoftShadows(Transform scene)
        {
            var barnInfo = GaData.Info(GaLandmark.Barn);
            var houseInfo = GaData.Info(GaLandmark.House);
            var siloInfo = GaData.Info(GaLandmark.Silo);
            var windInfo = GaData.Info(GaLandmark.Windmill);
            var shedInfo = GaData.Info(GaLandmark.Shed);
            var hayInfo = GaData.Info(GaLandmark.Hay);
            var tractorInfo = GaData.Info(GaLandmark.Tractor);
            var combineInfo = GaData.Info(GaLandmark.Combine);
            GaWorldBuilder.SoftShadow(scene, art.Shadow, barnInfo.X, barnInfo.Z, 18f, 12f, 0.50f);
            GaWorldBuilder.SoftShadow(scene, art.Shadow, houseInfo.X, houseInfo.Z + 1f, 14f, 12f, 0.50f);
            GaWorldBuilder.SoftShadow(scene, art.Shadow, siloInfo.X, siloInfo.Z, 7f, 5f, 0.48f);
            GaWorldBuilder.SoftShadow(scene, art.Shadow, windInfo.X, windInfo.Z, 7f, 6f, 0.38f);
            GaWorldBuilder.SoftShadow(scene, art.Shadow, shedInfo.X, shedInfo.Z, 10f, 7.5f, 0.45f);
            GaWorldBuilder.SoftShadow(scene, art.Shadow, hayInfo.X + 1f, hayInfo.Z, 6f, 3.5f, 0.5f);
            tractorShadow = GaWorldBuilder.SoftShadow(scene, art.Shadow, tractorInfo.X, tractorInfo.Z, 5.4f, 3.5f, 0.62f);
            combineShadow = GaWorldBuilder.SoftShadow(scene, art.Shadow, combineInfo.X, combineInfo.Z, 8.5f, 6f, 0.55f);
        }

        private void BuildLights()
        {
            // Sun from world.ts: 0xffe4b1, 2.33, at (-33,21,21) toward (0,1,-6).
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            sunGo.transform.position = V(-33f, 21f, 21f);
            sunGo.transform.LookAt(V(0f, 1f, -6f));
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = HexColor(0xffe4b1u);
            sun.intensity = 2.33f;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.01f;
            sun.shadowNormalBias = 0.05f;
            sun.shadowNearPlane = 1f;
                        // HemisphereLight(0xddecff, 0xa28655, 1.45) + AmbientLight(0xe9d4b9, 0.17).
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = HexColor(0xddecffu) * 1.45f;
            RenderSettings.ambientGroundColor = HexColor(0xa28655u) * 1.45f;
            RenderSettings.ambientEquatorColor = HexColor(0xe9d4b9u) * 0.35f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = GaWorldBuilder.FogColor;
            RenderSettings.fogStartDistance = GaWorldBuilder.FogStart;
            RenderSettings.fogEndDistance = GaWorldBuilder.FogEnd;

            // ACESFilmic tone mapping at exposure 1.04 (log2(1.04) ~= 0.057 EV),
            // matching the prototype's renderer settings.
            var volumeGo = new GameObject("Global Volume");
            volumeGo.transform.SetParent(transform, false);
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = volume.profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            var grade = volume.profile.Add<ColorAdjustments>();
            grade.postExposure.Override(0.057f);
        }

        private void BuildDust(Transform scene)
        {
            const int count = 78;
            for (int i = 0; i < count; i++)
            {
                float x = (float)rng.Next() * 48f - 23f;
                float y = 0.9f + (float)rng.Next() * 5.8f;
                float z = 21f - (float)rng.Next() * 33f;
                float phase = (float)rng.Next() * Mathf.PI * 2f;
                dustSeeds.Add(new Vector4(x, y, z, phase));
            }
            var go = new GameObject("Dust");
            go.transform.SetParent(scene, false);
            dustSystem = go.AddComponent<ParticleSystem>();
            var main = dustSystem.main;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = 100f;
            main.maxParticles = count;
            var emission = dustSystem.emission;
            emission.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = GaWorldBuilder.MakeBasicTransparent(
                new Color(1f, 1f, 1f, 1f), art.Shadow);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            dustParticles = new ParticleSystem.Particle[count];
            dustSystem.Play();
        }

        private Mesh MakeIcosahedron()
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new[]
            {
                V(-1f, t, 0f), V(1f, t, 0f), V(-1f, -t, 0f), V(1f, -t, 0f),
                V(0f, -1f, t), V(0f, 1f, t), V(0f, -1f, -t), V(0f, 1f, -t),
                V(t, 0f, -1f), V(t, 0f, 1f), V(-t, 0f, -1f), V(-t, 0f, 1f),
            };
            var faces = new[]
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            var mesh = new Mesh { name = "DebrisIcosahedron" };
            var positions = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++) positions[i] = verts[i].normalized;
            mesh.SetVertices(positions);
            mesh.SetIndices(faces, MeshTopology.Triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private Material DebrisMaterial(uint hex)
        {
            if (!debrisMaterials.TryGetValue(hex, out var mat))
            {
                mat = GaStructures.PlainLit("#" + hex.ToString("x6"));
                debrisMaterials[hex] = mat;
            }
            return mat;
        }

        private void BuildDebrisPool(Transform scene)
        {
            var mesh = MakeIcosahedron();
            var root = new GameObject("Debris");
            root.transform.SetParent(scene, false);
            for (int i = 0; i < 100; i++)
            {
                var go = GaGeo.MeshObject(root.transform, mesh, DebrisMaterial(0xf9ca65u));
                var rend = go.GetComponent<Renderer>();
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                go.SetActive(false);
                debrisPool.Add(go);
            }
        }

        private void BuildTractorTrack()
        {
            var ti = GaData.Info(GaLandmark.Tractor);
            tractorTrack = new GaCatmullRom(new[]
            {
                V(ti.X, 0f, ti.Z), V(11.5f, 0f, -3.97f), V(10.25f, 0f, -5.42f),
                V(13.4f, 0f, -6.06f), V(17.0f, 0f, -5.51f), V(22.63f, 0f, -4.89f),
                V(23.32f, 0f, -3.64f), V(19.9f, 0f, -3.34f),
            }, true);
            float yawDeg = tractor.Root.transform.localEulerAngles.y;
            if (yawDeg > 180f) yawDeg -= 360f;
            tractorYawRad = yawDeg * Mathf.Deg2Rad;
        }

        private void RegisterColliders()
        {
            void Obb(GaLandmark id, float halfX, float halfZ, float yawRad)
            {
                var info = GaData.Info(id);
                player.Colliders.Add(new GaCollider
                {
                    Center = V(info.X, 0f, info.Z),
                    HalfExtents = new Vector2(halfX, halfZ),
                    YawRad = yawRad,
                });
            }
            void Circle(float x, float z, float radius)
            {
                player.Colliders.Add(new GaCollider
                {
                    Center = V(x, 0f, z),
                    Radius = radius,
                    IsCircle = true,
                });
            }

            Obb(GaLandmark.House, 4.35f, 3.35f, -0.17f);
            Obb(GaLandmark.Barn, 5.2f, 4.35f, 0.245f);
            Obb(GaLandmark.Shed, 3.5f, 2.55f, 0f);
            Obb(GaLandmark.Trough, 1.1f, 0.55f, 0f);

            var silo = GaData.Info(GaLandmark.Silo);
            Circle(silo.X, silo.Z, 1.55f);
            var wind = GaData.Info(GaLandmark.Windmill);
            Circle(wind.X, wind.Z, 1.75f);
            var hayInfo = GaData.Info(GaLandmark.Hay);
            Circle(hayInfo.X + 1.0f, hayInfo.Z - 0.2f, 2.1f);
            var orchardInfo = GaData.Info(GaLandmark.Orchard);
            Circle(orchardInfo.X, orchardInfo.Z, 0.9f);
            for (int i = 1; i < GaVegetation.TreePositions.Length; i++)
            {
                var p = GaVegetation.TreePositions[i];
                Circle(p.x, p.y, 0.75f);
            }

            tractorCollider = new GaCollider
            {
                Center = tractor.Root.transform.position,
                Radius = 2.0f,
                IsCircle = true,
                Dynamic = true,
            };
            player.Colliders.Add(tractorCollider);
            combineCollider = new GaCollider
            {
                Center = combine.Root.transform.position,
                Radius = 2.2f,
                IsCircle = true,
                Dynamic = true,
            };
            player.Colliders.Add(combineCollider);
        }

        private void BuildMarkerPoints()
        {
            var houseInfo = GaData.Info(GaLandmark.House);
            var windInfo = GaData.Info(GaLandmark.Windmill);
            var barnInfo = GaData.Info(GaLandmark.Barn);
            var wheatInfo = GaData.Info(GaLandmark.Wheat);
            markerPoints[GaLandmark.House] = V(houseInfo.X + 1.46f, 6.45f, houseInfo.Z + 2.89f);
            markerPoints[GaLandmark.Windmill] = V(windInfo.X + 1.91f, 8.10f, windInfo.Z + 1.25f);
            markerPoints[GaLandmark.Barn] = V(barnInfo.X + 1.88f, 7.74f, barnInfo.Z + 3.9f);
            markerPoints[GaLandmark.Wheat] = V(wheatInfo.X - 3.60f, 1.64f, wheatInfo.Z);
        }

        private void BuildGazePoints()
        {
            float cos20 = Mathf.Cos(20f * Mathf.Deg2Rad);
            float cos25 = Mathf.Cos(25f * Mathf.Deg2Rad);
            void Add(GaLandmark id, float height, float range, float cosLimit = -1f)
            {
                var info = GaData.Info(id);
                gazePoints.Add(new GazePoint
                {
                    Id = id,
                    Point = () => V(info.X, GaData.TerrainY(info.X, info.Z) + height, info.Z),
                    Range = range,
                    CosLimit = cosLimit < 0f ? cos20 : cosLimit,
                });
            }

            Add(GaLandmark.House, 2.7f, 10f);
            Add(GaLandmark.Windmill, 5.5f, 16f);
            Add(GaLandmark.Barn, 2.5f, 10f);
            Add(GaLandmark.Silo, 4.4f, 12f);
            Add(GaLandmark.Orchard, 3.0f, 10f);
            Add(GaLandmark.Shed, 1.8f, 10f);
            Add(GaLandmark.Gate, 0.6f, 8f);
            Add(GaLandmark.Trough, 0.55f, 7f);
            gazePoints.Add(new GazePoint
            {
                Id = GaLandmark.Tractor,
                Point = () => tractor.Root.transform.position + Vector3.up * 1.2f,
                Range = 9f,
                CosLimit = cos20,
            });
            gazePoints.Add(new GazePoint
            {
                Id = GaLandmark.Combine,
                Point = () => combine.Root.transform.position + Vector3.up * 1.8f,
                Range = 12f,
                CosLimit = cos20,
            });
            var hayInfo = GaData.Info(GaLandmark.Hay);
            gazePoints.Add(new GazePoint
            {
                Id = GaLandmark.Hay,
                Point = () => V(hayInfo.X + 0.9f, 1.0f, hayInfo.Z),
                Range = 9f,
                CosLimit = cos20,
            });
            gazePoints.Add(new GazePoint
            {
                Id = GaLandmark.Balloon,
                Point = () => balloon.transform.position,
                Range = 70f,
                CosLimit = cos25,
            });
        }

        // ---------- HUD wiring ----------

        private void WireHudCallbacks()
        {
            hud.OnExploreMode = () => { SetHarvestMode(false); RelockIfPlaying(); };
            hud.OnHarvestMode = () => { SetHarvestMode(true); RelockIfPlaying(); };
            hud.OnOpenMap = () => { hud.CloseDialogs(); hud.OpenMapDialog(); UnlockCursor(); };
            hud.OnOpenHelp = () => { hud.CloseDialogs(); hud.OpenHelpDialog(); UnlockCursor(); };
            hud.OnShopItem = id => BuyItem(id);
            hud.OnPhotoToggle = () => SetPhoto(!photo);
            hud.OnExitPhoto = () => SetPhoto(false);
            hud.OnPhotoCapture = () => CapturePhoto();
            hud.OnResetView = () => { ResetView(); RelockIfPlaying(); };
            hud.OnSoundToggle = () =>
            {
                muted = !muted;
                sound.SetMuted(muted);
                hud.SetSoundPressed(!muted);
            };
            hud.OnFullscreenToggle = () =>
            {
                Screen.fullScreen = !Screen.fullScreen;
                hud.SetFullscreenPressed(Screen.fullScreen);
            };
            hud.OnReseed = () =>
            {
                Reseed();
                hud.CloseDialogs();
                RelockIfPlaying();
            };
            hud.OnDetailClosed = () =>
            {
                selected = null;
                hud.SetMarkerSelected(null);
            };
            hud.OnVisitLandmark = id => Visit(id);
            hud.OnLandmarkAction = id => Act(id);
        }

        private bool IsFlag(GaLandmark id) => flags.TryGetValue(id, out var v) && v;

        private string ActionLabel(GaLandmark id)
        {
            if (id == GaLandmark.Shed) return "Open workbench";
            if (id == GaLandmark.Tractor)
                return driving == id ? "Hop out" : tractorOwned ? "Drive the tractor" : "Buy at the workbench";
            if (id == GaLandmark.Combine)
                return driving == id ? "Hop out" : combineOwned ? "Drive the combine" : "Buy at the workbench";
            var info = GaData.Info(id);
            return IsFlag(id) && !string.IsNullOrEmpty(info.Alternate) ? info.Alternate : info.Action;
        }

        private void Notify(string message, string detail, bool wheat)
        {
            hud.ShowToast(message, detail ?? "", wheat);
        }

        private void SetHarvestMode(bool harvest)
        {
            harvestMode = harvest;
            hud.SetMode(harvest);
            SetHintText(DefaultHint());
        }

        private string DefaultHint()
        {
            if (field != null && field.HarvestedEars == 0)
                return "Aim at golden wheat up close and hold E to pull ears by hand";
            return harvestMode
                ? "Hold E beside ripe wheat to pull ears one by one"
                : "WASD walk - Mouse look - E interact - follow a marker";
        }

        private void SetHintText(string text)
        {
            if (text == lastHint) return;
            lastHint = text;
            hud.SetHint(text);
        }

        private void SetPromptText(string text)
        {
            if (text == lastPrompt) return;
            lastPrompt = text;
            hud.SetPrompt(text);
        }

        // ---------- Cursor / photo ----------

        private bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;

        private void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void RelockIfPlaying()
        {
            if (started && !photo && !hud.IsDialogOpen) LockCursor();
        }

        private void SetPhoto(bool on)
        {
            if (photo == on) return;
            photo = on;
            hud.SetPhotoMode(on);
            if (on && started && !hud.IsDialogOpen) LockCursor();
        }

        private void CapturePhoto()
        {
            var cam = player.Cam;
            int w = Screen.width;
            int h = Screen.height;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
            var prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;
            rt.Release();
            Destroy(rt);
            string path = Path.Combine(Application.persistentDataPath, "golden-acres.png");
            File.WriteAllBytes(path, EncodePng(tex));
            Destroy(tex);
            SetPhoto(false);
            Notify("Photo saved", "", false);
        }

        // ---------- PNG writer (this Unity build has no ImageConversion) ----------

        /// <summary>Encodes a texture as PNG using stored (uncompressed) zlib
        /// blocks — dependency-free fallback for the missing EncodeToPNG.</summary>
        private static byte[] EncodePng(Texture2D tex)
        {
            int w = tex.width, h = tex.height;
            var pixels = tex.GetPixels32(); // rows are bottom-up
            var raw = new byte[h * (1 + w * 4)];
            int rp = 0;
            for (int y = 0; y < h; y++)
            {
                int srcY = h - 1 - y;
                raw[rp++] = 0; // filter: none
                for (int x = 0; x < w; x++)
                {
                    var c = pixels[srcY * w + x];
                    raw[rp++] = c.r;
                    raw[rp++] = c.g;
                    raw[rp++] = c.b;
                    raw[rp++] = c.a;
                }
            }
            using (var ms = new MemoryStream())
            {
                ms.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
                var ihdr = new byte[13];
                ihdr[0] = (byte)(w >> 24); ihdr[1] = (byte)(w >> 16); ihdr[2] = (byte)(w >> 8); ihdr[3] = (byte)w;
                ihdr[4] = (byte)(h >> 24); ihdr[5] = (byte)(h >> 16); ihdr[6] = (byte)(h >> 8); ihdr[7] = (byte)h;
                ihdr[8] = 8;  // bit depth
                ihdr[9] = 6;  // color type RGBA
                WritePngChunk(ms, "IHDR", ihdr);
                WritePngChunk(ms, "IDAT", ZlibStored(raw));
                WritePngChunk(ms, "IEND", new byte[0]);
                return ms.ToArray();
            }
        }

        private static void WritePngChunk(Stream stream, string type, byte[] data)
        {
            var len = new byte[4];
            len[0] = (byte)(data.Length >> 24); len[1] = (byte)(data.Length >> 16);
            len[2] = (byte)(data.Length >> 8); len[3] = (byte)data.Length;
            stream.Write(len, 0, 4);
            uint crc = 0xFFFFFFFFu;
            for (int i = 0; i < 4; i++)
            {
                byte b = (byte)type[i];
                stream.WriteByte(b);
                crc = Crc32Update(crc, b);
            }
            stream.Write(data, 0, data.Length);
            for (int i = 0; i < data.Length; i++) crc = Crc32Update(crc, data[i]);
            crc ^= 0xFFFFFFFFu;
            var crcBytes = new byte[4];
            crcBytes[0] = (byte)(crc >> 24); crcBytes[1] = (byte)(crc >> 16);
            crcBytes[2] = (byte)(crc >> 8); crcBytes[3] = (byte)crc;
            stream.Write(crcBytes, 0, 4);
        }

        private static uint Crc32Update(uint crc, byte b)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            return crc;
        }

        private static byte[] ZlibStored(byte[] data)
        {
            using (var ms = new MemoryStream())
            {
                ms.WriteByte(0x78); // zlib header: deflate, no compression window
                ms.WriteByte(0x01);
                int offset = 0;
                do
                {
                    int blockLen = Math.Min(65535, data.Length - offset);
                    bool final = offset + blockLen >= data.Length;
                    ms.WriteByte((byte)(final ? 1 : 0));
                    ms.WriteByte((byte)blockLen);
                    ms.WriteByte((byte)(blockLen >> 8));
                    int nlen = ~blockLen & 0xFFFF;
                    ms.WriteByte((byte)nlen);
                    ms.WriteByte((byte)(nlen >> 8));
                    ms.Write(data, offset, blockLen);
                    offset += blockLen;
                } while (offset < data.Length);
                uint a = 1, b = 0;
                for (int i = 0; i < data.Length; i++)
                {
                    a = (a + data[i]) % 65521;
                    b = (b + a) % 65521;
                }
                uint adler = (b << 16) | a;
                ms.WriteByte((byte)(adler >> 24));
                ms.WriteByte((byte)(adler >> 16));
                ms.WriteByte((byte)(adler >> 8));
                ms.WriteByte((byte)adler);
                return ms.ToArray();
            }
        }

        // ---------- Landmark actions (port of App.tsx act/inspect/visit) ----------

        private void Inspect(GaLandmark id)
        {
            selected = id;
            hud.SetMarkerSelected(id);
            hud.ShowDetail(GaData.Info(id), ActionLabel(id));
            sound.Chime(false);
        }

        private void Act(GaLandmark id)
        {
            if (id == GaLandmark.Wheat)
            {
                var camPos = player.Cam.transform.position;
                if (field.TryGetPullTile(camPos, player.Forward3D, out var tile, out _)) StartPullTile(tile);
                return;
            }
            if (id == GaLandmark.Silo)
            {
                Notify("Grain store", $"{field.HarvestedEars} of {GaData.WheatTotal} ears stored. You carry {FormatNum(grain)} grain.", true);
                return;
            }
            if (id == GaLandmark.Shed) { OpenShop(); return; }
            if (id == GaLandmark.Tractor || id == GaLandmark.Combine) { VehicleAct(id); return; }
            bool next = !IsFlag(id);
            flags[id] = next;
            Interact(id, next);
            sound.Chime(false);
            string message = next && Alternates.TryGetValue(id, out var alt) ? alt
                : Defaults.TryGetValue(id, out var def) ? def
                : GaData.Info(id).Name;
            Notify(message, "", false);
            if (hud.IsDetailVisibleFor(id))
                hud.ShowDetail(GaData.Info(id), ActionLabel(id));
        }

        private void Interact(GaLandmark id, bool active)
        {
            if (id == GaLandmark.Trough) splashT = time;
            if (id == GaLandmark.Balloon) waveT = time;
            if (id == GaLandmark.Hay) hayTurn -= Mathf.PI * 0.72f;
            if (id == GaLandmark.Orchard)
            {
                shakeT = time;
                var info = GaData.Info(GaLandmark.Orchard);
                for (int i = 0; i < 11; i++)
                {
                    particles.Add(new Particle
                    {
                        At = V(info.X + ((float)rng.Next() - 0.50f) * 3.85f,
                               5.67f + (float)rng.Next() * 1.63f,
                               info.Z + ((float)rng.Next() - 0.5f) * 3.2f),
                        Vel = V(((float)rng.Next() - 0.5f) * 0.9f,
                                (float)rng.Next() * 0.30f,
                                ((float)rng.Next() - 0.5f) * 0.95f),
                        Age = 0f,
                        Life = 7.5f,
                        Radius = 0.09f + (float)rng.Next() * 0.05f,
                        ColorHex = i % 3 == 0 ? 0xbca742u : 0xb84d2du,
                        Apple = true,
                    });
                }
            }
        }

        private void Visit(GaLandmark id)
        {
            var info = GaData.Info(id);
            Vector3 pos;
            Vector3 look;
            if (id == GaLandmark.Wheat)
            {
                pos = V(6.1f, 0f, 23.65f);
                look = V(4.9f, 1.53f, 7.21f);
            }
            else if (id == GaLandmark.Windmill)
            {
                pos = V(info.X - 0.7f, 0f, info.Z + 18.3f);
                look = V(info.X, 5.82f, info.Z);
            }
            else if (id == GaLandmark.Balloon)
            {
                pos = V(info.X + 4.2f, 0f, info.Z + 17.8f);
                look = V(info.X, 21.74f, info.Z);
            }
            else
            {
                float xx = id == GaLandmark.Tractor ? tractor.Root.transform.position.x : info.X;
                float zz = id == GaLandmark.Tractor ? tractor.Root.transform.position.z : info.Z;
                bool distant = id == GaLandmark.House || id == GaLandmark.Barn ||
                               id == GaLandmark.Silo || id == GaLandmark.Orchard;
                pos = V(xx + 2.65f, 0f, zz + (distant ? 18.2f : 9.4f));
                look = V(xx, distant ? (id == GaLandmark.Silo ? 4.37f : 3.20f) : 1.25f, zz);
            }

            pos.y = GaData.TerrainY(pos.x, pos.z);
            float yaw = Mathf.Atan2(look.x - pos.x, look.z - pos.z);
            float horiz = Mathf.Sqrt((look.x - pos.x) * (look.x - pos.x) + (look.z - pos.z) * (look.z - pos.z));
            float pitch = horiz > 0.01f
                ? Mathf.Clamp(Mathf.Atan2(look.y - (pos.y + player.EyeHeight), horiz), -1.5f, 1.5f)
                : 0f;
            player.Teleport(pos, yaw, pitch);
            if (field != null) field.CancelPulls();
            fieldTraveling = true;
            SetHarvestMode(id == GaLandmark.Wheat);
            hud.CloseDialogs();
            selected = id;
            hud.SetMarkerSelected(id);
            hud.ShowDetail(info, ActionLabel(id));
            RelockIfPlaying();
        }

        private void ResetView()
        {
            player.Teleport(spawnPos, spawnYaw, spawnPitch);
            if (field != null) field.CancelPulls();
            fieldTraveling = true;
            selected = null;
            hud.HideDetail();
            hud.SetMarkerSelected(null);
            Notify("Camera reset", "", false);
        }

        // ---------- Harvesting ----------

        private void StartPullTile(int tile)
        {
            Vector3 grip = handRoot != null
                ? handRoot.transform.TransformPoint(new Vector3(0f, -0.01f, -0.17f))
                : player.Cam.transform.position;
            field.TryStartPull(tile, grip);
        }

        private void OnTileHarvested(int tile)
        {
            if (!hintedFirstTile)
            {
                hintedFirstTile = true;
                Notify("First patch harvested!", "Every ear earns grain - spend it at the Tool Shed workbench.", true);
            }
            if (time - lastGrainSaveAt > 1.5f)
            {
                lastGrainSaveAt = time;
                SaveHarvested();
                SaveGrain();
            }
            UpdateProgress();
            RefreshMapPlots(false);
            PatchBurst(tile);
            if (field.HarvestedEars >= GaData.WheatTotal)
            {
                sound.Chime(true);
                Notify("Harvest complete!", $"All {GaData.WheatTotal} ears are in the silo.", true);
            }
            else if (time - lastChimeAt > 0.6f)
            {
                lastChimeAt = time;
                sound.Chime(false);
            }
        }

        private void UpdateProgress()
        {
            bool complete = field.HarvestedEars >= GaData.WheatTotal;
            hud.SetProgress(field.HarvestedEars, GaData.WheatTotal, complete);
        }

        private void RefreshMapPlots(bool force)
        {
            mapArt.SetHarvested(field.Tiles);
            hud.RefreshPlots();
        }

        private void Reseed()
        {
            field.Reseed();
            SaveHarvested();
            RefreshMapPlots(true);
            UpdateProgress();
            Notify("The field is ready again.", "", true);
        }

        /// <summary>Loads the golden-acres-field-v2 bitmap (port of harvest.ts).</summary>
        private byte[] LoadHarvested()
        {
            try
            {
                string saved = PlayerPrefs.GetString(SaveKey, "");
                if (saved.Length > 0)
                {
                    int ti = saved.IndexOf("\"tiles\"", StringComparison.Ordinal);
                    if (ti >= 0)
                    {
                        int start = saved.IndexOf('"', ti + 7);
                        int end = start >= 0 ? saved.IndexOf('"', start + 1) : -1;
                        if (start >= 0 && end > start)
                        {
                            var data = Convert.FromBase64String(saved.Substring(start + 1, end - start - 1));
                            if (data.Length == GaData.CropTotal) return data;
                        }
                    }
                }
            }
            catch { /* Storage can be disabled. */ }
            return null;
        }

        private void SaveHarvested()
        {
            try
            {
                string json = "{\"version\":2,\"seed\":" + GaData.FieldSeed +
                              ",\"columns\":" + GaData.CropColumns +
                              ",\"rows\":" + GaData.CropRows +
                              ",\"tiles\":\"" + Convert.ToBase64String(field.Tiles) + "\"}";
                PlayerPrefs.SetString(SaveKey, json);
                PlayerPrefs.Save();
            }
            catch { /* Storage can be disabled. */ }
        }

        // ---------- First-person hand (pulls ears by hand) ----------

        private static readonly Vector3 HandRestPos = new Vector3(0.33f, -0.33f, -0.48f);
        private static readonly Quaternion HandRestRot = Quaternion.Euler(24f, -16f, 8f);
        private static readonly Vector3 HandReachPos = new Vector3(0.14f, -0.20f, -0.92f);
        private static readonly Quaternion HandReachRot = Quaternion.Euler(34f, -5f, 0f);

        private void BuildHand(Transform camTransform)
        {
            handRoot = new GameObject("Hand");
            handRoot.transform.SetParent(camTransform, false);
            handRoot.transform.localPosition = HandRestPos;
            handRoot.transform.localRotation = HandRestRot;

            var sleeveMat = GaStructures.PlainLit("#5d6c46");
            var cuffMat = GaStructures.PlainLit("#46543a");
            var skinMat = GaStructures.PlainLit("#cf9868");
            var nailMat = GaStructures.PlainLit("#e9cdb2");
            if (skinMat.HasProperty("_Smoothness")) skinMat.SetFloat("_Smoothness", 0.38f);
            if (nailMat.HasProperty("_Smoothness")) nailMat.SetFloat("_Smoothness", 0.6f);

            // Palm volume from overlapping squashed spheres: main palm, domed
            // back of the hand, thumb mound, palm pad and finger-base pad.
            var palm = MakeHandPart(handRoot.transform, PrimitiveType.Sphere, skinMat, new Vector3(0f, 0f, -0.038f),
                Quaternion.identity, new Vector3(0.082f, 0.030f, 0.105f));
            palm.name = "Palm";
            var back = MakeHandPart(handRoot.transform, PrimitiveType.Sphere, skinMat, new Vector3(0f, 0.007f, -0.045f),
                Quaternion.Euler(-4f, 0f, 0f), new Vector3(0.076f, 0.022f, 0.088f));
            back.name = "HandBack";
            var thenar = MakeHandPart(handRoot.transform, PrimitiveType.Sphere, skinMat, new Vector3(-0.027f, -0.003f, -0.026f),
                Quaternion.Euler(0f, 28f, 0f), new Vector3(0.042f, 0.026f, 0.068f));
            thenar.name = "ThumbMound";
            var hypo = MakeHandPart(handRoot.transform, PrimitiveType.Sphere, skinMat, new Vector3(0.028f, -0.002f, -0.034f),
                Quaternion.Euler(0f, -12f, 0f), new Vector3(0.030f, 0.020f, 0.062f));
            hypo.name = "PalmPad";
            var pad = MakeHandPart(handRoot.transform, PrimitiveType.Sphere, skinMat, new Vector3(0f, -0.004f, -0.086f),
                Quaternion.identity, new Vector3(0.080f, 0.024f, 0.040f));
            pad.name = "FingerPad";

            // Fingers: pivot chains of tapered bones with joint spheres,
            // rounded fingertips and nails.
            fingerBases = new Transform[4];
            fingerTips = new Transform[4];
            float[] fx = { -0.0305f, -0.0102f, 0.0105f, 0.0300f };
            float[] fl = { 0.098f, 0.112f, 0.102f, 0.078f };
            float[] fr = { 0.0096f, 0.0102f, 0.0098f, 0.0084f };
            for (int i = 0; i < 4; i++)
            {
                var basePivot = new GameObject("Finger" + i);
                basePivot.transform.SetParent(handRoot.transform, false);
                basePivot.transform.localPosition = new Vector3(fx[i], -0.004f, -0.104f);
                float l1 = fl[i] * 0.52f;
                float l2 = fl[i] * 0.47f;
                float r1 = fr[i];
                float r2 = fr[i] * 0.86f;
                MakeBone(basePivot.transform, skinMat, Vector3.zero, new Vector3(0f, 0f, -l1), r1, r1 * 1.04f);
                var tipPivot = new GameObject("Joint" + i);
                tipPivot.transform.SetParent(basePivot.transform, false);
                tipPivot.transform.localPosition = new Vector3(0f, 0f, -l1);
                MakeBone(tipPivot.transform, skinMat, Vector3.zero, new Vector3(0f, 0f, -l2), r2, r2 * 0.92f);
                var tipBall = MakeHandPart(tipPivot.transform, PrimitiveType.Sphere, skinMat,
                    new Vector3(0f, 0f, -l2), Quaternion.identity, new Vector3(r2 * 1.9f, r2 * 1.7f, r2 * 2.7f));
                tipBall.name = "Fingertip";
                var nail = MakeHandPart(tipPivot.transform, PrimitiveType.Sphere, nailMat,
                    new Vector3(0f, r2 * 0.72f, -l2 * 0.78f), Quaternion.Euler(-14f, 0f, 0f),
                    new Vector3(r2 * 1.45f, 0.0035f, l2 * 0.42f));
                nail.name = "Nail";
                fingerBases[i] = basePivot.transform;
                fingerTips[i] = tipPivot.transform;
            }

            // Thumb: two tapered bones riding on the thenar mound.
            var thumbPivot = new GameObject("Thumb");
            thumbPivot.transform.SetParent(handRoot.transform, false);
            thumbPivot.transform.localPosition = new Vector3(-0.034f, -0.004f, -0.028f);
            MakeBone(thumbPivot.transform, skinMat, Vector3.zero, new Vector3(0f, 0f, -0.052f), 0.0115f, 0.011f);
            var thumbJoint = new GameObject("ThumbJoint");
            thumbJoint.transform.SetParent(thumbPivot.transform, false);
            thumbJoint.transform.localPosition = new Vector3(0f, 0f, -0.052f);
            MakeBone(thumbJoint.transform, skinMat, Vector3.zero, new Vector3(0f, 0f, -0.040f), 0.0098f, 0.0092f);
            var thumbBall = MakeHandPart(thumbJoint.transform, PrimitiveType.Sphere, skinMat,
                new Vector3(0f, 0f, -0.040f), Quaternion.identity, new Vector3(0.018f, 0.016f, 0.026f));
            thumbBall.name = "ThumbTip";
            var thumbNail = MakeHandPart(thumbJoint.transform, PrimitiveType.Sphere, nailMat,
                new Vector3(0f, 0.0072f, -0.030f), Quaternion.Euler(-14f, 0f, 0f), new Vector3(0.014f, 0.0035f, 0.020f));
            thumbNail.name = "ThumbNail";
            thumbBase = thumbPivot.transform;
            thumbTip = thumbJoint.transform;

            // Forearm: bare wrist, rolled cuff, then the sleeve leaving frame.
            MakeBone(handRoot.transform, skinMat, new Vector3(0.004f, -0.004f, 0.030f), new Vector3(0.042f, -0.034f, 0.088f), 0.027f, 0.026f);
            MakeBone(handRoot.transform, cuffMat, new Vector3(0.040f, -0.032f, 0.084f), new Vector3(0.062f, -0.052f, 0.118f), 0.031f, 0.030f);
            MakeBone(handRoot.transform, sleeveMat, new Vector3(0.058f, -0.049f, 0.112f), new Vector3(0.135f, -0.135f, 0.235f), 0.033f, 0.031f);

            SetHandCurl(handCurl);
            handRoot.SetActive(false);
        }

        /// <summary>Cylinder bone from a to b with a joint sphere at b (parent space).</summary>
        private GameObject MakeBone(Transform parent, Material material, Vector3 a, Vector3 b, float radius, float endRadius)
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            var seg = MakeHandPart(parent, PrimitiveType.Cylinder, material, (a + b) * 0.5f,
                len > 1e-6f ? Quaternion.FromToRotation(Vector3.up, dir / len) : Quaternion.identity,
                new Vector3(radius * 2f, Mathf.Max(0.001f, len), radius * 2f));
            seg.name = "Bone";
            var joint = MakeHandPart(parent, PrimitiveType.Sphere, material, b,
                Quaternion.identity, new Vector3(endRadius * 2f, endRadius * 2f, endRadius * 2f));
            joint.name = "JointBall";
            return seg;
        }

        private GameObject MakeHandPart(Transform parent, PrimitiveType type, Material material, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            var part = GameObject.CreatePrimitive(type);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localRotation = localRot;
            part.transform.localScale = localScale;
            var collider = part.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part;
        }

        private static readonly float[] FingerRestBase = { 10f, 6f, 8f, 14f };
        private static readonly float[] FingerRestTip = { 14f, 10f, 12f, 20f };

        /// <summary>Curls the fingers/thumb (0 = open, 1 = closed around an ear),
        /// on top of a relaxed natural resting curve.</summary>
        private void SetHandCurl(float curl)
        {
            if (fingerBases != null)
            {
                for (int i = 0; i < fingerBases.Length; i++)
                {
                    float splay = (1.5f - i) * 4f;
                    fingerBases[i].localRotation = Quaternion.Euler(-(FingerRestBase[i] + 58f * curl), splay, 0f);
                    fingerTips[i].localRotation = Quaternion.Euler(-(FingerRestTip[i] + 72f * curl), 0f, 0f);
                }
            }
            if (thumbBase != null)
            {
                thumbBase.localRotation = Quaternion.Euler(-(8f + 46f * curl), 42f - 18f * curl, 10f);
                thumbTip.localRotation = Quaternion.Euler(-(6f + 52f * curl), 0f, 0f);
            }
        }

        private void UpdateHand(float dt, bool showHand)
        {
            if (handRoot == null) return;
            handRoot.SetActive(showHand);
            if (!showHand) return;
            var camTr = player.Cam.transform;
            Vector3 targetPos;
            Quaternion targetRot;
            float lambda;
            float curlTarget;
            if (field != null && field.IsPulling)
            {
                // Put the wrist behind the grip point so the fingers wrap the
                // exact ear the field is pulling; the ear vertex animation
                // follows the same grip point, so hand and ear move together.
                Vector3 grip = field.PullGripPoint;
                Vector3 away = camTr.position - grip;
                if (away.sqrMagnitude < 1e-6f) away = -camTr.forward;
                away.Normalize();
                Vector3 wrist = grip + away * 0.16f + Vector3.up * 0.05f;
                Quaternion worldRot = Quaternion.LookRotation(away, camTr.up);
                targetPos = camTr.InverseTransformPoint(wrist);
                targetRot = Quaternion.Inverse(camTr.rotation) * worldRot;
                lambda = 26f;
                curlTarget = 0.12f + 0.88f * field.PullGrab01;
            }
            else
            {
                bool aiming = pullTile >= 0;
                targetPos = aiming
                    ? Vector3.Lerp(HandRestPos, HandReachPos, 0.6f)
                    : HandRestPos;
                targetRot = aiming
                    ? Quaternion.Slerp(HandRestRot, HandReachRot, 0.6f)
                    : HandRestRot;
                lambda = 7f;
                curlTarget = aiming ? 0.45f : 0.25f;
            }
            float bob = Mathf.Sin(time * 1.7f) * 0.004f;
            var tr = handRoot.transform;
            float a = 1f - Mathf.Exp(-lambda * dt);
            tr.localPosition = Vector3.Lerp(tr.localPosition, targetPos + new Vector3(0f, bob, 0f), a);
            tr.localRotation = Quaternion.Slerp(tr.localRotation, targetRot, a);
            handCurl = Damp(handCurl, curlTarget, lambda, dt);
            SetHandCurl(handCurl);
        }

        private static float Smooth01(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        // ---------- Grain, upgrades and the workbench ----------

        private const string GrainKey = "golden-acres-grain-v1";
        private static readonly int[] BootsPrices = { 150, 600, 2000 };
        private static readonly int[] ArmPrices = { 200, 800, 2500 };
        private static readonly int[] SicklePrices = { 250, 1000, 3000 };
        private static readonly int[] BasketPrices = { 300, 1200, 4000 };
        private const int TractorPrice = 8000;
        private const int CombinePrice = 40000;

        private static string FormatNum(int value)
        {
            string digits = value.ToString();
            var sb = new System.Text.StringBuilder(digits.Length + digits.Length / 3);
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) sb.Append(' ');
                sb.Append(digits[i]);
            }
            return sb.ToString();
        }

        private void LoadGrain()
        {
            try
            {
                string saved = PlayerPrefs.GetString(GrainKey, "");
                if (saved.Length == 0) return;
                grain = Mathf.Max(0, GrainInt(saved, "grain", 0));
                tiers[0] = Mathf.Clamp(GrainInt(saved, "boots", 0), 0, 3);
                tiers[1] = Mathf.Clamp(GrainInt(saved, "arm", 0), 0, 3);
                tiers[2] = Mathf.Clamp(GrainInt(saved, "sickle", 0), 0, 3);
                tiers[3] = Mathf.Clamp(GrainInt(saved, "basket", 0), 0, 3);
                tractorOwned = GrainInt(saved, "tractor", 0) != 0;
                combineOwned = GrainInt(saved, "combine", 0) != 0;
            }
            catch { /* Storage can be disabled. */ }
        }

        private void SaveGrain()
        {
            try
            {
                string json = "{\"grain\":" + grain +
                              ",\"boots\":" + tiers[0] +
                              ",\"arm\":" + tiers[1] +
                              ",\"sickle\":" + tiers[2] +
                              ",\"basket\":" + tiers[3] +
                              ",\"tractor\":" + (tractorOwned ? 1 : 0) +
                              ",\"combine\":" + (combineOwned ? 1 : 0) + "}";
                PlayerPrefs.SetString(GrainKey, json);
                PlayerPrefs.Save();
            }
            catch { /* Storage can be disabled. */ }
        }

        private static int GrainInt(string json, string key, int fallback)
        {
            int ki = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            if (ki < 0) return fallback;
            int start = json.IndexOf(':', ki);
            if (start < 0) return fallback;
            start++;
            while (start < json.Length && json[start] == ' ') start++;
            int val = 0;
            bool neg = false;
            bool any = false;
            while (start < json.Length && (char.IsDigit(json[start]) || json[start] == '-'))
            {
                if (json[start] == '-') neg = true;
                else { val = val * 10 + (json[start] - '0'); any = true; }
                start++;
            }
            return any ? (neg ? -val : val) : fallback;
        }

        private void ApplyUpgrades()
        {
            if (player != null) player.SpeedMultiplier = 1f + 0.2f * tiers[0];
            if (field != null)
            {
                float armMul = 1f + 0.35f * tiers[1];
                field.PullDurationSeconds = 0.7f / armMul;
                field.PullReachMeters = 3.4f + 0.7f * tiers[2];
                field.PullFallbackMeters = 2.2f + 0.6f * tiers[2];
            }
        }

        private void OpenShop()
        {
            RefreshShop();
            hud.OpenShopDialog();
            UnlockCursor();
        }

        private void RefreshShop()
        {
            var entries = new List<GaHud.ShopEntry>
            {
                UpgradeEntry(tiers[0], BootsPrices, t => $"Walk speed +{20 * (t + 1)}%  •  level {t}/3"),
                UpgradeEntry(tiers[1], ArmPrices, t => $"Pull speed +{Mathf.RoundToInt(35f * (t + 1))}%  •  level {t}/3"),
                UpgradeEntry(tiers[2], SicklePrices, t => $"Reach {(3.4f + 0.7f * (t + 1)).ToString("0.0")} m  •  level {t}/3"),
                UpgradeEntry(tiers[3], BasketPrices, t => $"Grain yield x{(1f + 0.5f * (t + 1)).ToString("0.0")}  •  level {t}/3"),
                VehicleEntry(tractorOwned, TractorPrice, "Drive it yourself with WASD"),
                VehicleEntry(combineOwned, CombinePrice, "Auto-harvests tiles at the header"),
            };
            hud.RefreshShop(grain, entries);
        }

        private GaHud.ShopEntry UpgradeEntry(int tier, int[] prices, Func<int, string> subtitle)
        {
            var e = new GaHud.ShopEntry { Subtitle = subtitle(tier) };
            if (tier >= 3)
            {
                e.PriceText = "—";
                e.ButtonText = "MAX";
                e.CanBuy = false;
            }
            else
            {
                e.PriceText = FormatNum(prices[tier]);
                e.ButtonText = "BUY";
                e.CanBuy = grain >= prices[tier];
            }
            return e;
        }

        private GaHud.ShopEntry VehicleEntry(bool owned, int price, string subtitle)
        {
            var e = new GaHud.ShopEntry { Subtitle = owned ? "Owned — press E beside it to drive" : subtitle };
            if (owned)
            {
                e.PriceText = "—";
                e.ButtonText = "OWNED";
                e.CanBuy = false;
            }
            else
            {
                e.PriceText = FormatNum(price);
                e.ButtonText = "BUY";
                e.CanBuy = grain >= price;
            }
            return e;
        }

        private void BuyItem(string id)
        {
            switch (id)
            {
                case "boots": BuyUpgrade(0, BootsPrices, "Swift Boots"); break;
                case "arm": BuyUpgrade(1, ArmPrices, "Strong Arms"); break;
                case "sickle": BuyUpgrade(2, SicklePrices, "Wide Sickle"); break;
                case "basket": BuyUpgrade(3, BasketPrices, "Grain Basket"); break;
                case "tractor":
                    if (!tractorOwned && grain >= TractorPrice)
                    {
                        grain -= TractorPrice;
                        tractorOwned = true;
                        SaveGrain();
                        sound.Chime(true);
                        Notify("Tractor purchased!", "Walk up to it and press E to drive.", true);
                    }
                    break;
                case "combine":
                    if (!combineOwned && grain >= CombinePrice)
                    {
                        grain -= CombinePrice;
                        combineOwned = true;
                        SaveGrain();
                        sound.Chime(true);
                        Notify("Combine purchased!", "Drive it through the wheat and the header does the rest.", true);
                    }
                    break;
            }
            RefreshShop();
        }

        private void BuyUpgrade(int index, int[] prices, string name)
        {
            int tier = tiers[index];
            if (tier >= 3 || grain < prices[tier]) return;
            grain -= prices[tier];
            tiers[index]++;
            ApplyUpgrades();
            SaveGrain();
            sound.Chime(true);
            Notify(name + " upgraded", "Level " + tiers[index] + " of 3.", true);
        }

        // ---------- Driving ----------

        private void VehicleAct(GaLandmark kind)
        {
            if (driving.HasValue) return;
            bool owned = kind == GaLandmark.Tractor ? tractorOwned : combineOwned;
            if (owned) EnterDriving(kind);
            else OpenShop();
        }

        private Transform VehicleRoot(GaLandmark kind) =>
            kind == GaLandmark.Tractor ? tractor.Root.transform : combine.Root.transform;

        private void EnterDriving(GaLandmark kind)
        {
            driving = kind;
            driveSpeed = 0f;
            driveYaw = VehicleRoot(kind).eulerAngles.y * Mathf.Deg2Rad;
            camOrbitYaw = 0f;
            camOrbitPitch = 0.34f;
            field.CancelPulls();
            sound.Chime(false);
            Notify(kind == GaLandmark.Tractor ? "Tractor started" : "Combine started",
                "WASD to drive • E to hop out", false);
        }

        private void ExitDriving()
        {
            if (!driving.HasValue) return;
            var kind = driving.Value;
            driving = null;
            var root = VehicleRoot(kind);
            var fwd = root.TransformDirection(new Vector3(-1f, 0f, 0f));
            fwd.y = 0f;
            fwd.Normalize();
            var right = Vector3.Cross(fwd, Vector3.up);
            var exitPos = root.position + right * (kind == GaLandmark.Combine ? 3.4f : 2.6f);
            exitPos.y = GaData.TerrainY(exitPos.x, exitPos.z);
            player.Teleport(exitPos, Mathf.Atan2(fwd.x, fwd.z), 0f);
            field.CancelPulls();
            fieldTraveling = true;
            SaveHarvested();
            SaveGrain();
            Notify(kind == GaLandmark.Tractor ? "Tractor parked" : "Combine parked", "", false);
        }

        private void UpdateDriving(float dt)
        {
            var kind = driving.Value;
            bool isCombine = kind == GaLandmark.Combine;
            var root = VehicleRoot(kind);
            float maxSpeed = isCombine ? 6.5f : 8.5f;
            float throttle = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 0.65f : 0f);
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) throttle *= 1.3f;
            throttle = Mathf.Clamp(throttle, -1f, 1f);
            float rate = throttle != 0f ? 4.5f : 9f;
            driveSpeed = Mathf.MoveTowards(driveSpeed, throttle * maxSpeed, rate * dt);
            float steer = (Input.GetKey(KeyCode.A) ? 1f : 0f) - (Input.GetKey(KeyCode.D) ? 1f : 0f);
            float speedSign = driveSpeed < -0.01f ? -1f : 1f;
            float turn = (isCombine ? 1.05f : 1.5f) * Mathf.Clamp01(Mathf.Abs(driveSpeed) / 2.5f) * speedSign;
            driveYaw += steer * turn * dt;
            root.rotation = Quaternion.Euler(0f, Deg(driveYaw), 0f);

            var fwd = root.TransformDirection(new Vector3(-1f, 0f, 0f));
            fwd.y = 0f;
            fwd.Normalize();
            var pos = root.position + fwd * (driveSpeed * dt);
            pos.y = GaData.TerrainY(pos.x, pos.z);
            pos = ResolveVehicleCollisions(pos, isCombine ? 1.7f : 1.35f, kind);
            root.position = pos;

            var wheels = isCombine ? combine.Wheels : tractor.Wheels;
            for (int i = 0; i < wheels.Count; i++)
            {
                var wheel = wheels[i];
                var we = wheel.Group.transform.localEulerAngles;
                we.z += driveSpeed / wheel.Radius * dt * Mathf.Rad2Deg;
                wheel.Group.transform.localEulerAngles = we;
            }
            if (isCombine)
            {
                if (Mathf.Abs(driveSpeed) > 0.3f)
                {
                    var re = combine.Reel.transform.localEulerAngles;
                    re.z += dt * 150f;
                    combine.Reel.transform.localEulerAngles = re;
                    CombineHarvest(pos, fwd);
                }
                if (combineShadow != null)
                {
                    combineShadow.transform.position = V(pos.x, pos.y + 0.035f, pos.z);
                    combineShadow.transform.rotation = Quaternion.Euler(-90f, 0f, Deg(-driveYaw));
                }
            }
            else if (tractorShadow != null)
            {
                tractorShadow.transform.position = V(pos.x, pos.y + 0.035f, pos.z);
                tractorShadow.transform.rotation = Quaternion.Euler(-90f, 0f, Deg(-driveYaw));
            }

            // The player avatar rides along (minimap/compass follow).
            player.transform.position = pos;

            // Chase camera with mouse orbit.
            camOrbitYaw -= Input.GetAxis("Mouse X") * 0.85f * Mathf.Deg2Rad;
            camOrbitPitch = Mathf.Clamp(camOrbitPitch + Input.GetAxis("Mouse Y") * 0.85f * Mathf.Deg2Rad, 0.06f, 1.15f);
            if (Input.GetKey(KeyCode.LeftArrow)) camOrbitYaw += 1.7f * dt;
            if (Input.GetKey(KeyCode.RightArrow)) camOrbitYaw -= 1.7f * dt;
            if (Input.GetKey(KeyCode.UpArrow)) camOrbitPitch = Mathf.Clamp(camOrbitPitch + 1.1f * dt, 0.06f, 1.15f);
            if (Input.GetKey(KeyCode.DownArrow)) camOrbitPitch = Mathf.Clamp(camOrbitPitch - 1.1f * dt, 0.06f, 1.15f);
            var orbitFwd = Quaternion.AngleAxis(camOrbitYaw * Mathf.Rad2Deg, Vector3.up) * fwd;
            float dist = isCombine ? 9.5f : 7.5f;
            var desired = pos + Vector3.up * (1.6f + dist * Mathf.Sin(camOrbitPitch)) - orbitFwd * (dist * Mathf.Cos(camOrbitPitch));
            var cam = player.Cam;
            float a = 1f - Mathf.Exp(-8f * dt);
            cam.transform.position = Vector3.Lerp(cam.transform.position, desired, a);
            var lookTarget = pos + Vector3.up * 1.7f + fwd * 3f;
            cam.transform.rotation = Quaternion.LookRotation(lookTarget - cam.transform.position);
        }

        private Vector3 ResolveVehicleCollisions(Vector3 pos, float radius, GaLandmark self)
        {
            for (int i = 0; i < player.Colliders.Count; i++)
            {
                var col = player.Colliders[i];
                if (col.Dynamic &&
                    ((self == GaLandmark.Tractor && col == tractorCollider) ||
                     (self == GaLandmark.Combine && col == combineCollider)))
                    continue;
                if (col.IsCircle)
                {
                    float dx = pos.x - col.Center.x;
                    float dz = pos.z - col.Center.z;
                    float dist = Mathf.Sqrt(dx * dx + dz * dz);
                    float minDist = col.Radius + radius;
                    if (dist < minDist && dist > 1e-4f)
                    {
                        pos.x = col.Center.x + dx / dist * minDist;
                        pos.z = col.Center.z + dz / dist * minDist;
                    }
                }
                else
                {
                    float cos = Mathf.Cos(-col.YawRad);
                    float sin = Mathf.Sin(-col.YawRad);
                    float rx = pos.x - col.Center.x;
                    float rz = pos.z - col.Center.z;
                    float lx = rx * cos + rz * sin;
                    float lz = -rx * sin + rz * cos;
                    float cx = Mathf.Clamp(lx, -col.HalfExtents.x, col.HalfExtents.x);
                    float cz = Mathf.Clamp(lz, -col.HalfExtents.y, col.HalfExtents.y);
                    if (Mathf.Abs(lx - cx) < 1e-6f && Mathf.Abs(lz - cz) < 1e-6f)
                    {
                        float penX = col.HalfExtents.x - Mathf.Abs(lx);
                        float penZ = col.HalfExtents.y - Mathf.Abs(lz);
                        if (penX < penZ) lx = Mathf.Sign(lx == 0f ? 1f : lx) * (col.HalfExtents.x + radius);
                        else lz = Mathf.Sign(lz == 0f ? 1f : lz) * (col.HalfExtents.y + radius);
                    }
                    else
                    {
                        float dx = lx - cx;
                        float dz = lz - cz;
                        float dist = Mathf.Sqrt(dx * dx + dz * dz);
                        if (dist < radius && dist > 1e-6f)
                        {
                            lx = cx + dx / dist * radius;
                            lz = cz + dz / dist * radius;
                        }
                        else continue;
                    }
                    pos.x = col.Center.x + lx * cos - lz * sin;
                    pos.z = col.Center.z + lx * sin + lz * cos;
                }
            }
            return pos;
        }

        private void CombineHarvest(Vector3 pos, Vector3 fwd)
        {
            var right = Vector3.Cross(fwd, Vector3.up);
            var center = pos + fwd * 3.3f;
            int r0 = int.MaxValue, r1 = int.MinValue, c0 = int.MaxValue, c1 = int.MinValue;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                var corner = center + right * (2.3f * sx) + fwd * (1.1f * sz);
                int r = Mathf.FloorToInt((corner.z - GaData.FieldBack) / GaData.TileSize);
                int c = Mathf.FloorToInt((corner.x - GaData.FieldLeft(corner.z)) / GaData.TileSize);
                r0 = Mathf.Min(r0, r); r1 = Mathf.Max(r1, r);
                c0 = Mathf.Min(c0, c); c1 = Mathf.Max(c1, c);
            }
            r0 = Mathf.Clamp(r0, 0, GaData.CropRows - 1);
            r1 = Mathf.Clamp(r1, 0, GaData.CropRows - 1);
            c0 = Mathf.Clamp(c0, 0, GaData.CropColumns - 1);
            c1 = Mathf.Clamp(c1, 0, GaData.CropColumns - 1);
            for (int r = r0; r <= r1; r++)
            for (int c = c0; c <= c1; c++)
            {
                int tile = r * GaData.CropColumns + c;
                if (!field.IsTileFree(tile)) continue;
                var tc = GaData.CropCenter(tile);
                var rel = new Vector3(tc.x - center.x, 0f, tc.y - center.z);
                if (Mathf.Abs(Vector3.Dot(rel, right)) > 2.3f || Mathf.Abs(Vector3.Dot(rel, fwd)) > 1.1f) continue;
                if (field.HarvestTileInstant(tile))
                    StrawBurstAt(new Vector3(tc.x, 0.8f, tc.y), 3);
            }
        }

        // ---------- Particles ----------

        private static readonly uint[] StrawPalette = { 0xf9ca65u, 0xe8a644u, 0xffdfa1u, 0xc8973fu };

        private void StrawBurstAt(Vector3 point, int count)
        {
            for (int i = 0; i < count; i++)
            {
                particles.Add(new Particle
                {
                    At = V(point.x + ((float)rng.Next() - 0.50f) * 0.4f,
                           point.y + (float)rng.Next() * 0.3f,
                           point.z + ((float)rng.Next() - 0.50f) * 0.4f),
                    Vel = V(((float)rng.Next() - 0.5f) * 1.8f,
                            0.73f + (float)rng.Next() * 2.72f,
                            ((float)rng.Next() - 0.5f) * 1.65f),
                    Age = 0f,
                    Life = 0.62f + (float)rng.Next() * 0.86f,
                    Radius = 0.038f + (float)rng.Next() * 0.061f,
                    ColorHex = StrawPalette[i % StrawPalette.Length],
                    Apple = false,
                });
            }
        }

        private void PatchBurst(int index)
        {
            var center = GaData.CropCenter(index);
            for (int i = 0; i < 26; i++)
            {
                particles.Add(new Particle
                {
                    At = V(center.x + ((float)rng.Next() - 0.50f) * 3.3f,
                           0.75f + (float)rng.Next() * 0.9f,
                           center.y + ((float)rng.Next() - 0.50f) * 2.09f),
                    Vel = V(((float)rng.Next() - 0.5f) * 1.8f,
                            0.73f + (float)rng.Next() * 2.72f,
                            ((float)rng.Next() - 0.5f) * 1.65f),
                    Age = 0f,
                    Life = 0.62f + (float)rng.Next() * 0.86f,
                    Radius = 0.038f + (float)rng.Next() * 0.061f,
                    ColorHex = StrawPalette[i % StrawPalette.Length],
                    Apple = false,
                });
            }
        }

        private void UpdateParticles(float dt)
        {
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    particles.RemoveAt(i);
                    continue;
                }
                p.At += p.Vel * dt;
                p.Vel.y -= dt * (p.Apple ? 8.5f : 3.12f);
                if (p.At.y < 0.09f)
                {
                    p.At.y = 0.09f;
                    p.Vel.y = -p.Vel.y * 0.27f;
                    p.Vel.x *= 0.74f;
                    p.Vel.z *= 0.74f;
                }
            }

            int count = Math.Min(particles.Count, debrisPool.Count);
            for (int i = 0; i < debrisPool.Count; i++)
            {
                var go = debrisPool[i];
                if (i >= count)
                {
                    if (go.activeSelf) go.SetActive(false);
                    continue;
                }
                var p = particles[i];
                float size = p.Radius * Math.Min(1f, (p.Life - p.Age) * 3f);
                go.SetActive(true);
                var rend = go.GetComponent<Renderer>();
                rend.sharedMaterial = DebrisMaterial(p.ColorHex);
                go.transform.position = p.At;
                go.transform.localScale = V(size, p.Apple ? size : size * 2.8f, size);
                go.transform.rotation = Quaternion.Euler(
                    Deg(p.Age * 3.8f), Deg(i * 0.51f), Deg(p.Age * 7f + i));
            }
        }

        private void UpdateDust(float t)
        {
            var color = new Color(0xfa / 255f, 0xd7 / 255f, 0x99 / 255f, 0.43f);
            for (int i = 0; i < dustSeeds.Count; i++)
            {
                var s = dustSeeds[i];
                dustParticles[i].position = V(
                    s.x + Mathf.Cos(s.w + t * 0.37f) * 0.60f,
                    s.y + Mathf.Sin(s.w + t * 0.85f) * 0.31f,
                    s.z + Mathf.Cos(s.w - t * 0.52f) * 0.46f);
                dustParticles[i].velocity = Vector3.zero;
                dustParticles[i].startColor = color;
                dustParticles[i].startSize = 0.068f;
                dustParticles[i].startLifetime = 100f;
                dustParticles[i].remainingLifetime = 100f;
                dustParticles[i].rotation = 0f;
            }
            dustSystem.SetParticles(dustParticles, dustSeeds.Count);
        }

        // ---------- World animation (port of the animate loop in world.ts) ----------

        private void AnimateWorld(float dt, float t)
        {
            spin = Damp(spin, IsFlag(GaLandmark.Windmill) ? 0f : 0.51f, 2.4f, dt);
            var rotor = windmill.Rotor.transform;
            var rotorEuler = rotor.localEulerAngles;
            rotorEuler.z -= spin * dt * Mathf.Rad2Deg;
            rotor.localEulerAngles = rotorEuler;
            windmill.Head.transform.localEulerAngles =
                new Vector3(0f, Mathf.Sin(t * 0.7f) * 0.037f * Mathf.Rad2Deg, 0f);

            barnAngle = Damp(barnAngle, IsFlag(GaLandmark.Barn) ? -1.37f : -0.16f, 5.1f, dt);
            barn.Left.transform.localEulerAngles = V(0f, Deg(barnAngle), 0f);
            barn.Right.transform.localEulerAngles = V(0f, Deg(-barnAngle), 0f);

            gateAngle = Damp(gateAngle, IsFlag(GaLandmark.Gate) ? 1.31f : 0f, 5.2f, dt);
            var gateEuler = gate.transform.localEulerAngles;
            gateEuler.y = Deg(gateAngle);
            gate.transform.localEulerAngles = gateEuler;

            houseLightI = Damp(houseLightI, IsFlag(GaLandmark.House) ? 0.012f : 0.67f, 6f, dt);
            GaStructures.SetEmissive(house.Light, WarmBase, houseLightI);
            porchI = Damp(porchI, IsFlag(GaLandmark.House) ? 0.012f : 2.1f, 6f, dt);
            GaStructures.SetEmissive(house.PorchLamp, LampBase, porchI);
            shedI = Damp(shedI, IsFlag(GaLandmark.Shed) ? 2.45f : 0.03f, 5.2f, dt);
            GaStructures.SetEmissive(shed.Light, LampBase, shedI);

            float wobble = Mathf.Max(0f, 1f - (t - shakeT) / 1.45f);
            orchard.transform.rotation = Quaternion.Euler(
                Deg(Mathf.Sin((t - shakeT) * 12f) * wobble * 0.021f),
                0f,
                Deg(Mathf.Sin(t * 1.3f) * 0.0037f + Mathf.Sin((t - shakeT) * 15.7f) * wobble * 0.038f));

            var balloonInfo = GaData.Info(GaLandmark.Balloon);
            float lift = Mathf.Sin(Mathf.Clamp((t - waveT) * 1.37f, 0f, Mathf.PI));
            balloon.transform.position = V(
                balloonInfo.X + Mathf.Sin(t * 0.38f) * 1.49f,
                21.85f + Mathf.Sin(t * 0.75f) * 0.48f + lift * 1.85f,
                balloonInfo.Z + Mathf.Cos(t * 0.41f) * 0.76f);
            balloon.transform.rotation = Quaternion.Euler(0f, 0f, Deg(Mathf.Sin(t * 0.70f) * 0.062f));

            hayAngle = Damp(hayAngle, hayTurn, 4.4f, dt);
            hay.Roll.transform.localEulerAngles = V(0f, hayRollBaseY, Deg(hayAngle));
            var hayPos = hay.Roll.transform.position;
            hayPos.x = 0.34f + Mathf.Sin(hayAngle) * 0.60f;
            hayPos.z = hayRollBaseZ;
            hay.Roll.transform.position = hayPos;

            if (IsFlag(GaLandmark.Tractor) && !tractorOwned && !driving.HasValue)
            {
                traveled += dt * 1.43f;
                float u = (traveled / tractorTrack.Length) % 1f;
                var point = tractorTrack.GetPointAt(u);
                tractor.Root.transform.position = point;
                var tangent = tractorTrack.GetTangentAt(u);
                float heading = Mathf.Atan2(tangent.z, -tangent.x);
                float diff = Mathf.Repeat(heading - tractorYawRad + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
                tractorYawRad += diff * Math.Min(1f, dt * 5f);
                tractor.Root.transform.rotation = Quaternion.Euler(0f, Deg(tractorYawRad), 0f);
                foreach (var wheel in tractor.Wheels)
                {
                    var we = wheel.Group.transform.localEulerAngles;
                    we.z += dt * 1.43f / wheel.Radius * Mathf.Rad2Deg;
                    wheel.Group.transform.localEulerAngles = we;
                }
                tractorShadow.transform.position = V(point.x, 0.035f, point.z);
                tractorShadow.transform.rotation = Quaternion.Euler(-90f, 0f, Deg(-tractorYawRad));
            }
            tractorCollider.Center = tractor.Root.transform.position;

            for (int i = 0; i < trough.Ripples.Count; i++)
            {
                float r = (t - splashT - i * 0.15f) / 0.97f;
                var ripple = trough.Ripples[i];
                bool visible = r >= 0f && r < 1f;
                ripple.SetActive(visible);
                if (visible)
                {
                    ripple.transform.localScale = V(r * 1.65f, 1f, r * 0.84f);
                    var mat = trough.RippleMaterials[i];
                    var c = mat.color;
                    c.a = (1f - r) * 0.57f;
                    mat.color = c;
                }
            }

            UpdateParticles(dt);
            UpdateDust(t);
        }

        // ---------- Gaze / interaction ----------

        private void UpdateGaze()
        {
            if (driving.HasValue)
            {
                pullTile = -1;
                hovered = null;
                SetPromptText("E — Hop out");
                SetHintText("WASD to drive • Mouse to look around");
                return;
            }
            pullTile = -1;
            hovered = null;

            var camPos = player.Cam.transform.position;
            var camDir = player.Forward3D;
            bool hasStalk = field.TryGetPullTile(camPos, camDir, out pullTile, out _);

            float bestDot = -2f;
            foreach (var gp in gazePoints)
            {
                var to = gp.Point() - camPos;
                float dist = to.magnitude;
                if (dist > gp.Range || dist < 0.01f) continue;
                float dot = Vector3.Dot(to / dist, camDir);
                if (dot > gp.CosLimit && dot > bestDot)
                {
                    bestDot = dot;
                    hovered = gp.Id;
                }
            }

            if (!hasStalk && hovered == null &&
                GaData.CropAt(player.Position.x, player.Position.z) >= 0)
            {
                hovered = GaLandmark.Wheat;
            }

            bool crosshairActive = hasStalk || hovered.HasValue;
            if (crosshairActive != lastCrosshairActive)
            {
                lastCrosshairActive = crosshairActive;
                hud.SetCrosshair(true, crosshairActive);
            }

            if (hasStalk)
            {
                SetPromptText("Hold E — pull one ear");
                SetHintText("Keep holding E to strip this patch ear by ear");
            }
            else if (hovered.HasValue)
            {
                var id = hovered.Value;
                SetPromptText("E — " + ActionLabel(id));
                string hint;
                if (id == GaLandmark.Wheat)
                    hint = "Aim down at the wheat heads and hold E";
                else if (id == GaLandmark.Shed)
                    hint = "Workbench: spend grain on upgrades, tractor & combine";
                else if (id == GaLandmark.Tractor && !tractorOwned)
                    hint = "Tractor: " + FormatNum(TractorPrice) + " grain at the Tool Shed workbench";
                else if (id == GaLandmark.Combine && !combineOwned)
                    hint = "Combine: " + FormatNum(CombinePrice) + " grain at the Tool Shed workbench";
                else
                    hint = "Press E to inspect " + GaData.Info(id).Name;
                SetHintText(hint);
            }
            else
            {
                SetPromptText("");
                SetHintText(DefaultHint());
            }
        }

        private void InteractPressed()
        {
            if (driving.HasValue) return;
            if (pullTile >= 0)
            {
                StartPullTile(pullTile);
                return;
            }
            if (!hovered.HasValue) return;
            var id = hovered.Value;
            if (id == GaLandmark.Wheat)
            {
                var camPos = player.Cam.transform.position;
                if (field.TryGetPullTile(camPos, player.Forward3D, out var tile, out _))
                {
                    StartPullTile(tile);
                    return;
                }
                Inspect(GaLandmark.Wheat);
                return;
            }
            if (hud.IsDetailVisibleFor(id)) Act(id);
            else Inspect(id);
        }

        // ---------- Projected markers ----------

        private void UpdateMarkers()
        {
            var cam = player.Cam;
            var ahead = player.Forward3D;
            // Collect candidates first, then declutter: the nearest label wins
            // and any label that would overlap a nearer one is hidden.
            var candidates = new List<(GaLandmark Id, Vector2 Local, float Dist)>();
            var hidden = new List<GaLandmark>();
            foreach (var id in GaData.Markers)
            {
                if (!markerPoints.TryGetValue(id, out var point))
                {
                    hidden.Add(id);
                    continue;
                }
                var to = point - cam.transform.position;
                bool inFront = Vector3.Dot(to, ahead) > 0.7f;
                var vp = cam.WorldToViewportPoint(point);
                float x = vp.x * Screen.width;
                float y = vp.y * Screen.height;
                bool visible = inFront && vp.z > 0f &&
                               x > 36f && x < Screen.width - 36f &&
                               y > 65f && y < Screen.height - 105f;
                if (!visible)
                {
                    hidden.Add(id);
                    continue;
                }
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        canvasRect, new Vector2(x, y), null, out var local))
                {
                    candidates.Add((id, local, to.magnitude));
                }
                else hidden.Add(id);
            }
            candidates.Sort((a, b) => a.Dist.CompareTo(b.Dist));
            var placed = new List<Vector2>();
            foreach (var cand in candidates)
            {
                bool overlaps = false;
                for (int i = 0; i < placed.Count; i++)
                {
                    if (Mathf.Abs(cand.Local.x - placed[i].x) < 150f &&
                        Mathf.Abs(cand.Local.y - placed[i].y) < 40f)
                    {
                        overlaps = true;
                        break;
                    }
                }
                if (overlaps)
                {
                    hidden.Add(cand.Id);
                    continue;
                }
                placed.Add(cand.Local);
                hud.SetMarker(cand.Id, cand.Local, true);
            }
            foreach (var id in hidden) hud.SetMarker(id, Vector2.zero, false);
        }

        // ---------- Main loop ----------

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.14f);
            time += dt;
            float t = time;

            bool dialogOpen = hud.IsDialogOpen;
            if (dialogOpen && CursorLocked) UnlockCursor();

            // Aspect-dependent FOV, ported from world.ts resize().
            var cam = player.Cam;
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            float smooth = Mathf.SmoothStep(0.45f, 1.14f, aspect);
            float fov = Mathf.Lerp(60.5f, 46.4f, smooth);
            if (Mathf.Abs(cam.fieldOfView - fov) > 0.01f) cam.fieldOfView = fov;

            bool playing = started && !dialogOpen;
            bool locked = CursorLocked;
            bool lookEnabled = playing && (locked || photo) && !driving.HasValue;
            bool moveEnabled = playing && locked && !photo && !driving.HasValue;
            player.UpdatePlayer(dt, lookEnabled, moveEnabled);
            if (driving.HasValue) UpdateDriving(dt);

            sky.transform.position = cam.transform.position;

            field.Update(cam, dt, fieldTraveling);
            fieldTraveling = false;
            UpdateHand(dt, playing && locked && !photo && !driving.HasValue);
            if (playing && locked && !photo && !driving.HasValue && !field.IsPulling &&
                (Input.GetMouseButton(0) || Input.GetKey(KeyCode.E)) &&
                field.TryGetPullTile(cam.transform.position, player.Forward3D, out var heldTile, out _))
            {
                StartPullTile(heldTile);
            }

            AnimateWorld(dt, t);

            // Click-to-lock / interact / capture.
            if (!dialogOpen && !photo)
            {
                if (!locked && Input.GetMouseButtonDown(0) &&
                    (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                {
                    LockCursor();
                    if (!started)
                    {
                        started = true;
                        hud.SetStarted();
                    }
                }
                else if (locked && Input.GetMouseButtonDown(0))
                {
                    InteractPressed();
                }
            }
            else if (photo && locked && Input.GetMouseButtonDown(0))
            {
                CapturePhoto();
            }

            // Keyboard.
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (dialogOpen) hud.CloseDialogs();
                else if (photo) SetPhoto(false);
                else if (locked) UnlockCursor();
            }
            if (!dialogOpen)
            {
                if (Input.GetKeyDown(KeyCode.E) && playing && locked && !photo)
                {
                    if (driving.HasValue) ExitDriving();
                    else InteractPressed();
                }
                if (Input.GetKeyDown(KeyCode.M))
                {
                    hud.CloseDialogs();
                    hud.OpenMapDialog();
                    UnlockCursor();
                }
                if (Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.Equals))
                {
                    hud.CloseDialogs();
                    hud.OpenHelpDialog();
                    UnlockCursor();
                }
                if (Input.GetKeyDown(KeyCode.P) && started) SetPhoto(!photo);
                if (Input.GetKeyDown(KeyCode.R) && !photo) ResetView();
                if (Input.GetKeyDown(KeyCode.Alpha1)) SetHarvestMode(false);
                if (Input.GetKeyDown(KeyCode.Alpha2)) SetHarvestMode(true);
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.H)) hud.CloseDialogs();
            }

            // HUD state.
            hud.SetHeading(player.HeadingDeg);
            hud.UpdateMapView(player.Position.x, player.Position.z, -player.HeadingDeg);

            bool gazeActive = playing && locked && !photo;
            if (gazeActive)
            {
                UpdateGaze();
                if (!lastCrosshairVisible)
                {
                    lastCrosshairVisible = true;
                    hud.SetCrosshair(true, lastCrosshairActive);
                }
            }
            else
            {
                if (lastCrosshairVisible)
                {
                    lastCrosshairVisible = false;
                    hud.SetCrosshair(false, false);
                }
                SetPromptText("");
                if (dialogOpen) SetHintText(DefaultHint());
            }

            if (!photo) UpdateMarkers();
        }
    }
}
