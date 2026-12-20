using UnityEngine;

namespace OrchardShift
{
    /// <summary>
    /// Golden dust motes drifting through the low sun around the player —
    /// cheap static quads that follow the camera with a slow sine wobble.
    /// </summary>
    public sealed class AmbientMotes : MonoBehaviour
    {
        private Transform[] motes;
        private Vector3[] offsets;
        private Vector3[] wobble;
        private Transform focus;

        public void Initialize(int count)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"))
            {
                color = new Color(1f, .93f, .74f)
            };
            motes = new Transform[count];
            offsets = new Vector3[count];
            wobble = new Vector3[count];
            var random = new System.Random(775);
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Sun mote");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = FarmFx.SharedQuad;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
                float size = .013f + (float)random.NextDouble() * .03f;
                go.transform.localScale = Vector3.one * size;
                go.transform.rotation = Quaternion.Euler(
                    (float)random.NextDouble() * 60f,
                    (float)random.NextDouble() * 360f,
                    (float)random.NextDouble() * 60f);
                offsets[i] = new Vector3(
                    -9f + (float)random.NextDouble() * 18f,
                    -1.4f + (float)random.NextDouble() * 5.6f,
                    -9f + (float)random.NextDouble() * 18f);
                wobble[i] = new Vector3(
                    .55f + (float)random.NextDouble() * 1.1f,
                    .4f + (float)random.NextDouble() * .9f,
                    .55f + (float)random.NextDouble() * 1.1f);
                motes[i] = go.transform;
            }
        }

        private void Update()
        {
            if (motes == null) return;
            if (focus == null)
            {
                var cam = Camera.main;
                focus = cam != null ? cam.transform : transform;
            }
            float t = Time.time;
            Vector3 centre = focus.position;
            for (int i = 0; i < motes.Length; i++)
            {
                if (motes[i] == null) continue;
                Vector3 o = offsets[i];
                Vector3 w = wobble[i];
                motes[i].position = centre + new Vector3(
                    o.x + Mathf.Sin(t * w.x + i * 1.31f) * .9f,
                    o.y + Mathf.Sin(t * w.y + i * 2.17f) * .55f,
                    o.z + Mathf.Cos(t * w.z + i * .73f) * .9f);
            }
        }
    }
}
