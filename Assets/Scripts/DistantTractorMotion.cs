using UnityEngine;

namespace OrchardShift
{
    /// <summary>
    /// Slow ping-pong traffic for the silhouette tractor on the east lane:
    /// it works the far road between the yard and the tree line, wheels
    /// turning, instead of sitting frozen for the whole session.
    /// </summary>
    public sealed class DistantTractorMotion : MonoBehaviour
    {
        public float speed = 3.6f;
        public float minZ = 38f;
        public float maxZ = 296f;
        public float laneX = 27f;
        public float wheelRadius = .55f;

        private Transform[] wheelPivots = System.Array.Empty<Transform>();
        private bool headingNorth = true;

        public void Initialize(Transform[] pivots)
        {
            wheelPivots = pivots ?? System.Array.Empty<Transform>();
            transform.position = new Vector3(laneX, 0f, Mathf.Clamp(transform.position.z, minZ, maxZ));
            transform.rotation = Quaternion.Euler(0f, headingNorth ? 0f : 180f, 0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float direction = headingNorth ? 1f : -1f;
            Vector3 p = transform.position;
            p.z += direction * speed * dt;
            p.y = Mathf.Sin(Time.time * 9f) * .015f;
            if (p.z > maxZ)
            {
                p.z = maxZ;
                headingNorth = false;
            }
            else if (p.z < minZ)
            {
                p.z = minZ;
                headingNorth = true;
            }
            transform.position = p;
            transform.rotation = Quaternion.Euler(0f, headingNorth ? 0f : 180f, 0f);
            float wheelDegrees = direction * (speed / Mathf.Max(.05f, wheelRadius)) * Mathf.Rad2Deg * dt;
            foreach (var pivot in wheelPivots)
            {
                if (pivot != null) pivot.Rotate(Vector3.right, wheelDegrees, Space.Self);
            }
        }
    }
}
