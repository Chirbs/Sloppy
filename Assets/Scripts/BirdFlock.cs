using UnityEngine;

namespace OrchardShift
{
    /// <summary>
    /// A small flock of dark birds circling the field and pond, wings flapping
    /// in bursts. They stay grounded on the ground (and hidden) at night and
    /// in heavy rain, following the live daylight/weather state.
    /// </summary>
    public sealed class BirdFlock : MonoBehaviour
    {
        private struct Bird
        {
            public Transform Root;
            public Transform WingLeft;
            public Transform WingRight;
            public float Radius;
            public float Phase;
            public float HeightOffset;
        }

        private Bird[] birds;
        private Renderer[] renderers;

        public static void Create(Transform parent)
        {
            var go = new GameObject("Bird flock");
            go.transform.SetParent(parent, false);
            go.AddComponent<BirdFlock>().Build();
        }

        private void Build()
        {
            var feather = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.10f, .11f, .14f)
            };
            feather.SetFloat("_Smoothness", .55f);
            feather.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            var bodyMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.13f, .12f, .11f)
            };
            bodyMaterial.SetFloat("_Smoothness", .6f);

            const int count = 11;
            birds = new Bird[count];
            var collected = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < count; i++)
            {
                var root = new GameObject("Bird " + (i + 1));
                root.transform.SetParent(transform, false);
                var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                body.name = "Body";
                Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(root.transform, false);
                body.transform.localScale = new Vector3(.13f, .11f, .46f);
                body.GetComponent<Renderer>().sharedMaterial = bodyMaterial;
                collected.Add(body.GetComponent<Renderer>());

                var left = MakeWing(root.transform, feather, -1f, collected);
                var right = MakeWing(root.transform, feather, 1f, collected);
                birds[i] = new Bird
                {
                    Root = root.transform,
                    WingLeft = left,
                    WingRight = right,
                    Radius = 9f + (i % 4) * 3.2f,
                    Phase = i * 1.37f,
                    HeightOffset = (i % 3 - 1) * 1.1f
                };
            }
            renderers = collected.ToArray();
        }

        private static Transform MakeWing(Transform parent, Material material, float side,
            System.Collections.Generic.List<Renderer> collected)
        {
            var wing = new GameObject(side < 0f ? "Left wing" : "Right wing");
            wing.transform.SetParent(parent, false);
            wing.AddComponent<MeshFilter>().sharedMesh = FarmFx.SharedQuad;
            var renderer = wing.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            collected.Add(renderer);
            wing.transform.localScale = new Vector3(.9f, .24f, 1f);
            wing.transform.localPosition = new Vector3(.52f * side, 0f, 0f);
            return wing.transform;
        }

        private void Update()
        {
            if (birds == null) return;
            float t = Time.time;
            float activity = AtmosphereSystem.CurrentDaylight
                             * (1f - AtmosphereSystem.CurrentRainIntensity * .85f)
                             * (1f - Mathf.Clamp01(AtmosphereSystem.CurrentWindStrength - .9f) * .5f);
            bool visible = activity > .12f;
            foreach (var renderer in renderers)
            {
                if (renderer != null) renderer.enabled = visible;
            }
            if (!visible) return;

            Vector3 center = new Vector3(
                Mathf.Sin(t * .055f) * 26f,
                15.5f + Mathf.Sin(t * .13f) * 2.2f,
                74f + Mathf.Cos(t * .041f) * 52f);
            float angularSpeed = .16f;
            for (int i = 0; i < birds.Length; i++)
            {
                var bird = birds[i];
                if (bird.Root == null) continue;
                float a = t * angularSpeed + bird.Phase;
                Vector3 offset = new Vector3(
                    Mathf.Cos(a) * bird.Radius,
                    bird.HeightOffset + Mathf.Sin(t * .9f + bird.Phase * 2f) * .5f,
                    Mathf.Sin(a) * bird.Radius * .72f);
                bird.Root.position = center + offset;
                Vector3 velocity = new Vector3(
                    -Mathf.Sin(a) * bird.Radius,
                    Mathf.Cos(t * .9f + bird.Phase * 2f) * .45f,
                    Mathf.Cos(a) * bird.Radius * .72f);
                if (velocity.sqrMagnitude > .001f)
                    bird.Root.rotation = Quaternion.LookRotation(velocity.normalized, Vector3.up);

                // Flap in bursts with short glides between, like real swallows.
                float burst = .5f + .5f * Mathf.Sin(t * .7f + bird.Phase * 1.9f);
                float amp = Mathf.Lerp(18f, 62f, burst * burst);
                float flap = Mathf.Sin(t * 21f + bird.Phase * 3f) * amp;
                if (bird.WingLeft != null) bird.WingLeft.localRotation = Quaternion.Euler(90f, 0f, -flap);
                if (bird.WingRight != null) bird.WingRight.localRotation = Quaternion.Euler(90f, 0f, flap);
            }
        }
    }
}
