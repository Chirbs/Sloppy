using System.Collections.Generic;
using UnityEngine;

namespace OrchardShift
{
    /// <summary>
    /// Dependency-free feedback effects: debris bursts (harvest, chaff, sowing)
    /// and floating "+N" counters. Built from plain quads with URP Unlit so no
    /// particle shader has to be present in the build.
    /// </summary>
    public static class FarmFx
    {
        private static Mesh quadMesh;
        private static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();
        private static Font floatFont;

        public static Mesh SharedQuad
        {
            get
            {
                if (quadMesh == null)
                {
                    quadMesh = new Mesh
                    {
                        name = "Fx quad",
                        vertices = new[]
                        {
                            new Vector3(-.5f, -.5f, 0f), new Vector3(.5f, -.5f, 0f),
                            new Vector3(-.5f, .5f, 0f), new Vector3(.5f, .5f, 0f)
                        },
                        uv = new[]
                        {
                            new Vector2(0f, 0f), new Vector2(1f, 0f),
                            new Vector2(0f, 1f), new Vector2(1f, 1f)
                        },
                        triangles = new[] { 0, 2, 1, 2, 3, 1 }
                    };
                    quadMesh.RecalculateNormals();
                    quadMesh.RecalculateBounds();
                }
                return quadMesh;
            }
        }

        private static Material MaterialFor(Color color)
        {
            if (!Materials.TryGetValue(color, out var material) || material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                material = new Material(shader) { color = color };
                Materials[color] = material;
            }
            return material;
        }

        /// <summary>One-shot debris burst: gravity, tumble and shrink over <paramref name="life"/> seconds.</summary>
        public static void Burst(Vector3 position, Color color, int count, float speed, float size, float life, Vector3 bias)
        {
            var material = MaterialFor(color);
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Field fleck");
                go.transform.position = position;
                go.transform.rotation = Random.rotation;
                go.transform.localScale = Vector3.one * (size * Random.Range(.55f, 1.35f));
                go.AddComponent<MeshFilter>().sharedMesh = SharedQuad;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
                go.AddComponent<FxParticle>().Launch(bias + Random.insideUnitSphere * speed, life);
            }
        }

        /// <summary>Rising, camera-facing "+N" counter in the world.</summary>
        public static void FloatText(Vector3 position, string text, Color color)
        {
            if (floatFont == null)
            {
                floatFont = Resources.Load<Font>("Fonts/FiraSans-Medium");
                if (floatFont == null)
                    floatFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            var go = new GameObject("Floating counter");
            go.transform.position = position;
            var label = go.AddComponent<TextMesh>();
            label.text = text;
            label.font = floatFont;
            label.fontSize = 48;
            label.characterSize = .022f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = color;
            var textRenderer = go.GetComponent<MeshRenderer>();
            if (textRenderer != null && floatFont.material != null)
                textRenderer.sharedMaterial = floatFont.material;
            go.AddComponent<FloatingText>();
        }
    }

    /// <summary>Ballistic debris: gravity, spin, shrink, then self-destruct.</summary>
    public sealed class FxParticle : MonoBehaviour
    {
        private Vector3 velocity;
        private float life = .6f;
        private float age;
        private Vector3 baseScale = Vector3.one;

        public void Launch(Vector3 initialVelocity, float duration)
        {
            velocity = initialVelocity;
            life = Mathf.Max(.05f, duration);
            baseScale = transform.localScale;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = age / life;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            velocity += Vector3.up * (-6.5f * Time.deltaTime);
            transform.position += velocity * Time.deltaTime;
            transform.Rotate(0f, 0f, 260f * Time.deltaTime, Space.Self);
            transform.localScale = baseScale * (1f - t * t * .85f);
        }
    }

    /// <summary>Rises, faces the camera, fades out.</summary>
    public sealed class FloatingText : MonoBehaviour
    {
        private TextMesh label;
        private Color start = Color.white;
        private float age;
        private Camera cam;

        private void Start()
        {
            label = GetComponent<TextMesh>();
            if (label != null) start = label.color;
            cam = Camera.main;
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            transform.position += Vector3.up * (.6f * Time.deltaTime);
            if (cam == null) cam = Camera.main;
            if (cam != null)
                transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
            float t = age / .95f;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            if (label != null)
            {
                var tint = start;
                tint.a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - .5f) / .5f));
                label.color = tint;
            }
        }
    }
}
