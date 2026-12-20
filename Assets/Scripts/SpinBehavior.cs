using UnityEngine;

namespace OrchardShift
{
    /// <summary>Constant rotation for machine drums and rollers (decorative motion).</summary>
    public sealed class SpinBehavior : MonoBehaviour
    {
        public Vector3 localAxis = Vector3.up;
        public float degreesPerSecond = 160f;

        private void Update()
        {
            transform.Rotate(localAxis, degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
