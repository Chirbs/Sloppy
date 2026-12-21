using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrchardShift
{
    /// <summary>
    /// Live weather visuals driven by AtmosphereSystem: camera-volume rain
    /// streaks slanted by the wind, expanding splash rings on the ground and
    /// drifting ground-mist banks for foggy mornings. All textures are
    /// generated procedurally at startup; no extra art assets are required.
    /// </summary>
    public sealed class WeatherEffects : MonoBehaviour
    {
        private const int RainDrops = 900;
        private const int SplashCount = 160;
        private const int MistBanks = 14;

        private Camera viewCamera;
        private Material rainMaterial;
        private Material splashMaterial;
        private Material mistMaterial;
        private GameObject rainRoot;
        private Mesh rainMesh;
        private Mesh splashMesh;
        private readonly Vector3[] rainVertices = new Vector3[RainDrops * 4];
        private readonly Vector3[] splashVertices = new Vector3[SplashCount * 4];
        private readonly Drop[] drops = new Drop[RainDrops];
        private readonly Splash[] splashes = new Splash[SplashCount];
        private readonly Transform[] mistQuads = new Transform[MistBanks];
        private readonly Vector3[] mistPositions = new Vector3[MistBanks];
        private int splashCursor;
        private float splashAccum;
        private float rainIntensity;
        private float mistAmount;
        private float windStrength = .5f;
        private Vector2 windDirection = new Vector2(1f, .25f);

        private struct Drop
        {
            public Vector3 Position;
            public float Speed;
            public float Length;
        }

        private struct Splash
        {
            public Vector3 Position;
            public float Age;
            public float Life;
            public float MaxRadius;
            public bool Active;
        }

        public void Initialize(Camera camera)
        {
            viewCamera = camera;
            rainMaterial = UnlitTransparent(BuildStreakTexture(), new Color(.72f, .84f, .96f, 0f));
            splashMaterial = UnlitTransparent(BuildRingTexture(), new Color(.8f, .9f, 1f, 0f));
            mistMaterial = UnlitTransparent(BuildMistTexture(), new Color(.92f, .94f, .96f, 0f));
            BuildRainMesh();
            BuildSplashMesh();
            BuildMistBanks();
        }

        public void SetConditions(float rain, float mist, float wind, Vector2 direction)
        {
            rainIntensity = Mathf.Clamp01(rain);
            mistAmount = Mathf.Clamp01(mist);
            windStrength = Mathf.Max(0f, wind);
            if (direction.sqrMagnitude > .001f) windDirection = direction.normalized;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || viewCamera == null) return;
            UpdateRain(dt);
            UpdateSplashes(dt);
            UpdateMist(dt);
        }

        // ------------------------------------------------------------------ rain

        private void BuildRainMesh()
        {
            rainRoot = new GameObject("Rain volume");
            rainRoot.transform.SetParent(transform, false);
            rainMesh = new Mesh { name = "Rain streaks", indexFormat = IndexFormat.UInt32 };
            var uvs = new Vector2[RainDrops * 4];
            var normals = new Vector3[RainDrops * 4];
            var triangles = new int[RainDrops * 6];
            var rng = new System.Random(4711);
            for (int i = 0; i < RainDrops; i++)
            {
                drops[i] = new Drop
                {
                    Position = RandomDropPosition(rng),
                    Speed = 17f + (float)rng.NextDouble() * 9f,
                    Length = .55f + (float)rng.NextDouble() * .5f
                };
                int v = i * 4;
                normals[v] = normals[v + 1] = normals[v + 2] = normals[v + 3] = Vector3.up;
                uvs[v] = new Vector2(0f, 0f);
                uvs[v + 1] = new Vector2(1f, 0f);
                uvs[v + 2] = new Vector2(1f, 1f);
                uvs[v + 3] = new Vector2(0f, 1f);
                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
            rainMesh.vertices = rainVertices;
            rainMesh.normals = normals;
            rainMesh.uv = uvs;
            rainMesh.triangles = triangles;
            rainMesh.bounds = new Bounds(Vector3.zero, new Vector3(80f, 40f, 80f));
            var filter = rainRoot.AddComponent<MeshFilter>();
            filter.sharedMesh = rainMesh;
            var renderer = rainRoot.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = rainMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Vector3 RandomDropPosition(System.Random rng) =>
            new Vector3((float)(rng.NextDouble() * 2.0 - 1.0) * 23f,
                        (float)(rng.NextDouble() * 20.0 - 4.0),
                        (float)(rng.NextDouble() * 2.0 - 1.0) * 23f);

        private void UpdateRain(float dt)
        {
            bool raining = rainIntensity > .02f;
            rainRoot.SetActive(raining);
            if (!raining) return;
            rainMaterial.SetColor("_BaseColor", new Color(.72f, .84f, .96f, rainIntensity * .55f));
            Vector3 cameraPosition = viewCamera.transform.position;
            rainRoot.transform.position = new Vector3(cameraPosition.x, cameraPosition.y + 1.5f, cameraPosition.z);
            int activeDrops = Mathf.RoundToInt(RainDrops * rainIntensity);
            Vector3 camForward = viewCamera.transform.forward;
            var rng = new System.Random(9000 + splashCursor);
            for (int i = 0; i < RainDrops; i++)
            {
                if (i >= activeDrops)
                {
                    rainVertices[i * 4] = rainVertices[i * 4 + 1] = rainVertices[i * 4 + 2] = rainVertices[i * 4 + 3] = drops[0].Position;
                    continue;
                }
                var drop = drops[i];
                Vector3 fallVelocity = new Vector3(windDirection.x * windStrength * 7f,
                                                   -drop.Speed,
                                                   windDirection.y * windStrength * 7f);
                drop.Position += fallVelocity * dt;
                if (drop.Position.y < -3.5f || Mathf.Abs(drop.Position.x) > 24f || Mathf.Abs(drop.Position.z) > 24f)
                    drop.Position = RandomDropPosition(rng) + new Vector3(0f, 15f, 0f);
                drops[i] = drop;
                Vector3 fallDir = fallVelocity.normalized;
                Vector3 side = Vector3.Cross(fallDir, camForward);
                if (side.sqrMagnitude < .001f) side = viewCamera.transform.right;
                side.Normalize();
                float halfWidth = .014f + drop.Length * .012f;
                Vector3 a = drop.Position - fallDir * (drop.Length * .5f);
                Vector3 b = drop.Position + fallDir * (drop.Length * .5f);
                int v = i * 4;
                rainVertices[v] = a - side * halfWidth;
                rainVertices[v + 1] = a + side * halfWidth;
                rainVertices[v + 2] = b + side * halfWidth;
                rainVertices[v + 3] = b - side * halfWidth;
            }
            rainMesh.vertices = rainVertices;
            rainMesh.bounds = new Bounds(Vector3.zero, new Vector3(80f, 40f, 80f));
        }

        // ------------------------------------------------------------------ splashes

        private void BuildSplashMesh()
        {
            splashMesh = new Mesh { name = "Rain splashes", indexFormat = IndexFormat.UInt32 };
            var uvs = new Vector2[SplashCount * 4];
            var normals = new Vector3[SplashCount * 4];
            var triangles = new int[SplashCount * 6];
            for (int i = 0; i < SplashCount; i++)
            {
                int v = i * 4;
                normals[v] = normals[v + 1] = normals[v + 2] = normals[v + 3] = Vector3.up;
                uvs[v] = new Vector2(0f, 0f);
                uvs[v + 1] = new Vector2(1f, 0f);
                uvs[v + 2] = new Vector2(1f, 1f);
                uvs[v + 3] = new Vector2(0f, 1f);
                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 2;
                triangles[t + 2] = v + 1;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 3;
                triangles[t + 5] = v + 2;
                splashVertices[v] = splashVertices[v + 1] = splashVertices[v + 2] = splashVertices[v + 3] = new Vector3(0f, -10f, 0f);
            }
            splashMesh.vertices = splashVertices;
            splashMesh.normals = normals;
            splashMesh.uv = uvs;
            splashMesh.triangles = triangles;
            splashMesh.bounds = new Bounds(Vector3.zero, new Vector3(1000f, 100f, 1000f));
            var splashObject = new GameObject("Rain splash rings");
            splashObject.transform.SetParent(transform, false);
            splashObject.AddComponent<MeshFilter>().sharedMesh = splashMesh;
            var renderer = splashObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = splashMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void UpdateSplashes(float dt)
        {
            bool raining = rainIntensity > .05f;
            splashMaterial.SetColor("_BaseColor", new Color(.8f, .9f, 1f, raining ? rainIntensity * .5f : 0f));
            if (raining)
            {
                splashAccum += rainIntensity * 95f * dt;
                Vector3 cameraPosition = viewCamera.transform.position;
                while (splashAccum >= 1f)
                {
                    splashAccum -= 1f;
                    int i = splashCursor;
                    splashCursor = (splashCursor + 1) % SplashCount;
                    float angle = UnityEngine.Random.value * Mathf.PI * 2f;
                    float radius = Mathf.Sqrt(UnityEngine.Random.value) * 19f;
                    splashes[i] = new Splash
                    {
                        Position = new Vector3(cameraPosition.x + Mathf.Cos(angle) * radius, .06f,
                                               cameraPosition.z + Mathf.Sin(angle) * radius),
                        Age = 0f,
                        Life = .42f + UnityEngine.Random.value * .4f,
                        MaxRadius = .3f + UnityEngine.Random.value * .42f,
                        Active = true
                    };
                }
            }
            for (int i = 0; i < SplashCount; i++)
            {
                int v = i * 4;
                if (!splashes[i].Active)
                {
                    splashVertices[v] = splashVertices[v + 1] = splashVertices[v + 2] = splashVertices[v + 3] = new Vector3(0f, -10f, 0f);
                    continue;
                }
                splashes[i].Age += dt;
                float t = splashes[i].Age / splashes[i].Life;
                if (t >= 1f)
                {
                    splashes[i].Active = false;
                    splashVertices[v] = splashVertices[v + 1] = splashVertices[v + 2] = splashVertices[v + 3] = new Vector3(0f, -10f, 0f);
                    continue;
                }
                float r = Mathf.Lerp(.08f, splashes[i].MaxRadius, t);
                Vector3 c = splashes[i].Position;
                splashVertices[v] = new Vector3(c.x - r, c.y, c.z - r);
                splashVertices[v + 1] = new Vector3(c.x + r, c.y, c.z - r);
                splashVertices[v + 2] = new Vector3(c.x + r, c.y, c.z + r);
                splashVertices[v + 3] = new Vector3(c.x - r, c.y, c.z + r);
            }
            splashMesh.vertices = splashVertices;
            splashMesh.bounds = new Bounds(Vector3.zero, new Vector3(1000f, 100f, 1000f));
        }

        // ------------------------------------------------------------------ mist banks

        private void BuildMistBanks()
        {
            var rng = new System.Random(2026);
            for (int i = 0; i < MistBanks; i++)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Ground mist bank";
                quad.transform.SetParent(transform, false);
                UnityEngine.Object.Destroy(quad.GetComponent<Collider>());
                mistPositions[i] = new Vector3((float)(rng.NextDouble() * 2.0 - 1.0) * 48f,
                                               .85f + (float)rng.NextDouble() * .9f,
                                               -18f + (float)rng.NextDouble() * 190f);
                quad.transform.position = mistPositions[i];
                quad.transform.localScale = new Vector3(20f + (float)rng.NextDouble() * 16f,
                                                         2.6f + (float)rng.NextDouble() * 1.6f, 1f);
                var renderer = quad.GetComponent<Renderer>();
                renderer.sharedMaterial = mistMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                mistQuads[i] = quad.transform;
            }
        }

        private void UpdateMist(float dt)
        {
            bool visible = mistAmount > .02f;
            mistMaterial.SetColor("_BaseColor", new Color(.92f, .94f, .96f, mistAmount * .3f));
            Vector3 cameraPosition = viewCamera.transform.position;
            Vector3 drift = new Vector3(windDirection.x, 0f, windDirection.y) * (windStrength * .8f + .25f);
            for (int i = 0; i < MistBanks; i++)
            {
                if (mistQuads[i] == null) continue;
                mistQuads[i].gameObject.SetActive(visible);
                if (!visible) continue;
                Vector3 p = mistPositions[i] + drift * dt;
                if (p.x > 58f) p.x = -58f;
                if (p.x < -58f) p.x = 58f;
                if (p.z > 188f) p.z = -24f;
                if (p.z < -24f) p.z = 188f;
                mistPositions[i] = p;
                Vector3 toCamera = cameraPosition - p;
                float yaw = Mathf.Atan2(toCamera.x, toCamera.z) * Mathf.Rad2Deg;
                mistQuads[i].position = p;
                mistQuads[i].rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        // ------------------------------------------------------------------ textures / materials

        private static Material UnlitTransparent(Texture2D texture, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            var material = new Material(shader);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", color);
            return material;
        }

        private static Texture2D BuildStreakTexture()
        {
            const int w = 32, h = 128;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float fromBottom = y / (float)(h - 1); // v=0 edge of the quad
                float tail = Mathf.Pow(fromBottom, 1.6f);
                for (int x = 0; x < w; x++)
                {
                    float edge = 1f - Mathf.Abs(x / (float)(w - 1) * 2f - 1f);
                    float a = Mathf.Clamp01(tail * .25f + edge * .75f) * (0.25f + 0.75f * tail);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static Texture2D BuildRingTexture()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x / (float)size - .5f) * 2f;
                float dy = (y / (float)size - .5f) * 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ring = Mathf.Exp(-Mathf.Pow((r - .62f) / .16f, 2f));
                float inner = Mathf.Exp(-Mathf.Pow(r / .3f, 2f)) * .35f;
                float a = Mathf.Clamp01(ring + inner) * Mathf.Clamp01(1f - r);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static Texture2D BuildMistTexture()
        {
            const int w = 256, h = 128;
            var rng = new System.Random(606);
            const int blobs = 30;
            var cx = new float[blobs];
            var cy = new float[blobs];
            var cr = new float[blobs];
            for (int i = 0; i < blobs; i++)
            {
                cx[i] = (float)rng.NextDouble() * w;
                cy[i] = h * .3f + (float)rng.NextDouble() * h * .4f;
                cr[i] = 18f + (float)rng.NextDouble() * 46f;
            }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float density = 0f;
                for (int i = 0; i < blobs; i++)
                {
                    float dx = (x - cx[i]) / cr[i];
                    float dy = (y - cy[i]) / (cr[i] * .42f);
                    float d = dx * dx + dy * dy;
                    if (d < 1f) density += (1f - d) * (1f - d);
                }
                float vertical = Mathf.Clamp01(1f - Mathf.Abs(y / (float)(h - 1) * 2f - 1f) * 1.4f);
                float a = Mathf.Clamp01(density * .5f) * vertical * .85f;
                pixels[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }
    }
}
