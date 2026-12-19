using UnityEngine;

namespace OrchardShift
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class FarmVehicle : MonoBehaviour
    {
        [SerializeField] private float maxSpeed = 12f;
        [SerializeField] private float acceleration = 8f;
        [SerializeField] private float turnRate = 42f;
        private Rigidbody body;
        private FirstPersonController driver;
        private Transform seat;
        private float throttle;
        private float currentSpeed;
        private float harvestAccumulator;
        private float mouseYaw;

        public bool IsOccupied => driver != null;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = 1800f;
            body.linearDamping = 1.5f;
            body.angularDamping = 5f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            var seatObject = new GameObject("Driver seat");
            seatObject.transform.SetParent(transform, false);
            seatObject.transform.localPosition = new Vector3(0f, 2.05f, -.72f);
            seat = seatObject.transform;
        }

        public void Enter(FirstPersonController controller)
        {
            if (driver != null || controller == null) return;
            driver = controller;
            currentSpeed = 0f;
            driver.EnterVehicle(this, seat);
        }

        public void Exit()
        {
            if (driver == null) return;
            var oldDriver = driver;
            driver = null;
            throttle = 0f;
            currentSpeed = 0f;
            oldDriver.ExitVehicle(transform.position - transform.right * 2.5f + Vector3.up * .1f);
        }

        public void Look(float yawDelta)
        {
            if (driver != null) mouseYaw += yawDelta;
        }

        private void FixedUpdate()
        {
            if (driver == null) return;
            float input = Input.GetAxisRaw("Vertical");
            float steering = Input.GetAxisRaw("Horizontal");
            float targetSpeed = input * maxSpeed;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.fixedDeltaTime);
            float direction = Mathf.Abs(currentSpeed) < .1f ? 1f : Mathf.Sign(currentSpeed);
            body.MoveRotation(body.rotation * Quaternion.Euler(0f, mouseYaw + steering * turnRate * direction * Time.fixedDeltaTime, 0f));
            mouseYaw = 0f;
            body.MovePosition(body.position + transform.forward * (currentSpeed * Time.fixedDeltaTime));
            throttle = input;
        }

        private void OnTriggerStay(Collider other)
        {
            if (driver == null || Mathf.Abs(throttle) < .2f || Mathf.Abs(currentSpeed) < 1f) return;
            var patch = other.GetComponentInParent<WheatPatch>();
            if (patch == null) return;
            harvestAccumulator += Time.fixedDeltaTime * Mathf.Abs(throttle) * Mathf.Abs(currentSpeed);
            if (harvestAccumulator < .35f) return;
            harvestAccumulator = 0f;
            driver.Game?.HarvestFromVehicle(patch, 2500L * Mathf.Max(1, driver.Game.CombineLevel));
        }
    }
}
