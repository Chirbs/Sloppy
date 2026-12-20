using UnityEngine;

namespace OrchardShift
{
    /// <summary>Slowly drifts procedural cloud billboards across the sky with wrap-around.</summary>
    public sealed class CloudField : MonoBehaviour
    {
        private Transform[] clouds = System.Array.Empty<Transform>();
        private float[] speeds = System.Array.Empty<float>();

        public void Initialize(Transform[] cloudTransforms, float[] driftSpeeds)
        {
            clouds = cloudTransforms ?? System.Array.Empty<Transform>();
            speeds = driftSpeeds ?? System.Array.Empty<float>();
        }

        private void Update()
        {
            for (int i = 0; i < clouds.Length; i++)
            {
                if (clouds[i] == null) continue;
                Vector3 p = clouds[i].position;
                p.x += speeds[i] * Time.deltaTime;
                if (p.x > 420f) p.x = -420f;
                clouds[i].position = p;
            }
        }
    }
}
