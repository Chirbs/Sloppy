using UnityEngine;

namespace OrchardShift
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class FarmVehicle : MonoBehaviour
    {
        [SerializeField] private float maxSpeed = 13f;
        [SerializeField] private float acceleration = 6.5f;
        [SerializeField] private float turnRate = 42f;
        private Rigidbody body;
        private FirstPersonController driver;
        private Transform seat;
        private Transform reel;
        private AudioSource engine;
        private float throttle;
        private float currentSpeed;
        private float harvestFraction;
        private bool inUnloadZone;
        private float mouseYaw;
        private float nextChaff;

        public bool IsOccupied => driver != null;

        /// <summary>Header reel rotor, spun while harvesting (set by the world builder).</summary>
        public Transform Reel
        {
            set => reel = value;
        }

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

            var engineClip = Resources.Load<AudioClip>("Audio/engine");
            if (engineClip != null)
            {
                var audioObject = new GameObject("Combine engine");
                audioObject.transform.SetParent(transform, false);
                engine = audioObject.AddComponent<AudioSource>();
                engine.clip = engineClip;
                engine.loop = true;
                engine.playOnAwake = false;
                engine.spatialBlend = .75f;
                engine.rolloffMode = AudioRolloffMode.Linear;
                engine.minDistance = 8f;
                engine.maxDistance = 90f;
                engine.volume = 0f;
            }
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
            oldDriver.ExitVehicle(transform.position - transform.right * 3.6f + Vector3.up * .1f, transform.rotation);
        }

        public void Look(float yawDelta)
        {
            if (driver != null) mouseYaw += yawDelta;
        }

        private void Update()
        {
            if (engine == null) return;
            bool active = driver != null && (driver.Game == null || !driver.Game.InputLocked) && Mathf.Abs(currentSpeed) > .4f;
            float target = active ? .3f + .45f * Mathf.Abs(throttle) : 0f;
            engine.volume = Mathf.MoveTowards(engine.volume, target, Time.deltaTime * .8f);
            if (active && !engine.isPlaying) engine.Play();
            engine.pitch = .75f + .35f * Mathf.Abs(currentSpeed) / maxSpeed;
            if (!active && engine.volume <= .005f && engine.isPlaying) engine.Stop();

            if (reel != null && driver != null && Mathf.Abs(currentSpeed) > .5f)
                reel.Rotate(220f * Time.deltaTime, 0f, 0f, Space.Self);
        }

        private void FixedUpdate()
        {
            if (driver == null) return;
            bool creep = inUnloadZone;
            inUnloadZone = false;
            bool frozen = driver.Game != null && driver.Game.InputLocked;
            float input = frozen ? 0f : Input.GetAxisRaw("Vertical");
            float steering = frozen ? 0f : Input.GetAxisRaw("Horizontal");
            float targetSpeed = input * maxSpeed * (creep ? .35f : 1f);
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.fixedDeltaTime);
            float direction = Mathf.Abs(currentSpeed) < .1f ? 1f : Mathf.Sign(currentSpeed);
            body.MoveRotation(body.rotation * Quaternion.Euler(0f, mouseYaw + steering * turnRate * direction * Time.fixedDeltaTime, 0f));
            mouseYaw = 0f;
            body.MovePosition(body.position + transform.forward * (currentSpeed * Time.fixedDeltaTime));
            throttle = input;
        }

        private void OnTriggerStay(Collider other)
        {
            if (driver == null) return;

            if (other.GetComponent<UnloadZone>() != null)
            {
                inUnloadZone = true;
                driver.Game?.UnloadFromVehicle(Time.fixedDeltaTime);
                return;
            }

            if (Mathf.Abs(currentSpeed) < 1f) return;
            var patch = other.GetComponentInParent<WheatPatch>();
            if (patch == null) return;
            var game = driver.Game;
            if (game == null || game.CombineRateNow <= 0) return;
            float speedFactor = Mathf.Clamp01(Mathf.Abs(currentSpeed) / 5f);
            harvestFraction += game.CombineRateNow * Time.fixedDeltaTime * speedFactor;
            long take = (long)harvestFraction;
            if (take <= 0) return;
            harvestFraction -= take;
            game.HarvestFromVehicle(patch, take, transform.position + transform.forward * 3.4f);
            EmitChaff();
        }

        /// <summary>Straw dust kicked up by the spinning header while it cuts.</summary>
        private void EmitChaff()
        {
            if (Time.time < nextChaff) return;
            nextChaff = Time.time + .12f;
            FarmFx.Burst(
                transform.position + transform.forward * 3.4f + Vector3.up * .9f,
                new Color(.88f, .76f, .50f), 5, 1.5f, .045f, .55f,
                Vector3.up * 1.4f);
        }
    }
}
