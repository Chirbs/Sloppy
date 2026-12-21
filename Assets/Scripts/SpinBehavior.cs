using UnityEngine;

namespace OrchardShift
{
    /// <summary>Constant rotation for machine drums and rollers (decorative motion).</summary>
    public sealed class SpinBehavior : MonoBehaviour
    {
        public Vector3 localAxis = Vector3.up;
        public float degreesPerSecond = 160f;
        /// <summary>When true, the live weather wind (set by AtmosphereSystem) scales the spin.</summary>
        public bool useGlobalWind;

        /// <summary>Live wind multiplier (0 = calm, ~1.4 = storm), shared with the wind shaders.</summary>
        public static float GlobalWindMultiplier = 1f;

        private void Update()
        {
            float speed = degreesPerSecond * (useGlobalWind ? Mathf.Max(0f, GlobalWindMultiplier) : 1f);
            transform.Rotate(localAxis, speed * Time.deltaTime, Space.Self);
        }
    }
}
