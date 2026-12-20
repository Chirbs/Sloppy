using UnityEngine;

namespace OrchardShift
{
    /// <summary>
    /// Three butterflies wandering over the meadow and field margins:
    /// Lissajous flights with flapping wing quads.
    /// </summary>
    public sealed class Butterflies : MonoBehaviour
    {
        private struct Flyer
        {
            public Transform Root;
            public Transform WingLeft;
            public Transform WingRight;
            public Vector3 Home;
            public float Phase;
            public float Flap;
        }

        private Flyer[] flyers;
        private Material wingA;
        private Material wingB;
        private Material wingC;
        private Material bodyMaterial;

        public static void Create(Transform parent)
        {
            var go = new GameObject("Butterflies");
            go.transform.SetParent(parent, false);
            go.AddComponent<Butterflies>().Build();
        }

        private void Build()
        {
            wingA = WingMaterial(new Color(.95f, .45f, .12f));
            wingB = WingMaterial(new Color(.93f, .91f, .86f));
            wingC = WingMaterial(new Color(.96f, .80f, .20f));
            bodyMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.16f, .13f, .10f)
            };
            var homes = new[]
            {
                new Vector3(-28f, 1.35f, 16f),
                new Vector3(30f, 1.55f, 44f),
                new Vector3(-31f, 1.45f, 118f)
            };
            var wings = new[] { wingA, wingB, wingC };
            flyers = new Flyer[homes.Length];
            for (int i = 0; i < homes.Length; i++)
            {
                var root = new GameObject("Butterfly " + (i + 1));
                root.transform.SetParent(transform, false);
                root.transform.position = homes[i];

                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "Body";
                Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(root.transform, false);
                body.transform.localScale = new Vector3(.025f, .025f, .1f);
                body.GetComponent<Renderer>().sharedMaterial = bodyMaterial;

                flyers[i] = new Flyer
                {
                    Root = root.transform,
                    WingLeft = MakeWing(root.transform, wings[i], -1f),
                    WingRight = MakeWing(root.transform, wings[i], 1f),
                    Home = homes[i],
                    Phase = i * 2.4f,
                    Flap = 15f + i * 3f
                };
            }
        }

        private static Transform MakeWing(Transform parent, Material material, float side)
        {
            var wing = new GameObject(side < 0 ? "Left wing" : "Right wing");
            wing.transform.SetParent(parent, false);
            wing.AddComponent<MeshFilter>().sharedMesh = FarmFx.SharedQuad;
            wing.AddComponent<MeshRenderer>().sharedMaterial = material;
            wing.transform.localScale = new Vector3(.14f, .14f, .18f);
            wing.transform.localPosition = new Vector3(.055f * side, 0f, 0f);
            return wing.transform;
        }

        private static Material WingMaterial(Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = color
            };
            material.SetFloat("_Smoothness", .3f);
            return material;
        }

        private void Update()
        {
            if (flyers == null) return;
            float t = Time.time;
            for (int i = 0; i < flyers.Length; i++)
            {
                var f = flyers[i];
                if (f.Root == null) continue;
                Vector3 previous = f.Root.position;
                float phase = f.Phase;
                Vector3 next = f.Home + new Vector3(
                    Mathf.Sin(t * .5f + phase) * 2.3f,
                    Mathf.Sin(t * .9f + phase * 1.7f) * .35f,
                    Mathf.Cos(t * .37f + phase) * 2.3f);
                f.Root.position = next;
                Vector3 velocity = next - previous;
                if (velocity.sqrMagnitude > 1e-6f)
                    f.Root.rotation = Quaternion.LookRotation(velocity.normalized, Vector3.up);

                float flap = Mathf.Sin(t * f.Flap + phase) * 55f;
                if (f.WingLeft != null)
                    f.WingLeft.localRotation = Quaternion.Euler(90f, 0f, -flap);
                if (f.WingRight != null)
                    f.WingRight.localRotation = Quaternion.Euler(90f, 0f, flap);
            }
        }
    }
}
