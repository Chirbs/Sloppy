using UnityEngine;

namespace OrchardShift
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private float baseMoveSpeed = 5.0f;
        [SerializeField] private float lookSensitivity = 1.8f;
        [SerializeField] private float gravity = -24f;
        private CharacterController character;
        private FarmGame game;
        private float pitch;
        private float verticalSpeed;
        private float walkPhase;
        private FarmVehicle activeVehicle;

        public Camera ViewCamera => viewCamera;
        public FarmGame Game => game;

        public void Initialize(FarmGame owner, Camera cameraToUse)
        {
            game = owner;
            viewCamera = cameraToUse;
            character = GetComponent<CharacterController>();
        }

        public void EnterVehicle(FarmVehicle vehicle, Transform seat)
        {
            if (vehicle == null || seat == null || character == null) return;
            activeVehicle = vehicle;
            character.enabled = false;
            transform.SetParent(seat, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            viewCamera.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void ExitVehicle(Vector3 worldPosition)
        {
            transform.SetParent(null, true);
            transform.position = worldPosition;
            transform.rotation = Quaternion.identity;
            character.enabled = true;
            activeVehicle = null;
            verticalSpeed = 0f;
            pitch = 0f;
            viewCamera.transform.localRotation = Quaternion.identity;
        }

        private void Start()
        {
            character ??= GetComponent<CharacterController>();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            if (game == null || character == null) return;
            if (activeVehicle != null)
            {
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape))
                {
                    activeVehicle.Exit();
                    return;
                }
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    activeVehicle.Look(Input.GetAxisRaw("Mouse X") * lookSensitivity);
                    pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * lookSensitivity, -55f, 55f);
                    viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                }
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (game.WorkshopOpen) game.ToggleWorkshop();
                else
                {
                    bool unlock = Cursor.lockState == CursorLockMode.Locked;
                    Cursor.lockState = unlock ? CursorLockMode.None : CursorLockMode.Locked;
                    Cursor.visible = unlock;
                }
            }
            if (Input.GetKeyDown(KeyCode.U)) game.ToggleWorkshop();
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                bool unlock = Cursor.lockState == CursorLockMode.Locked;
                Cursor.lockState = unlock ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = unlock;
            }
            if (Cursor.lockState != CursorLockMode.Locked) return;

            float mouseX = Input.GetAxisRaw("Mouse X") * lookSensitivity;
            float mouseY = Input.GetAxisRaw("Mouse Y") * lookSensitivity;
            transform.Rotate(Vector3.up * mouseX);
            pitch = Mathf.Clamp(pitch - mouseY, -82f, 82f);
            viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            float x = Input.GetAxisRaw("Horizontal");
            float z = Input.GetAxisRaw("Vertical");
            Vector3 planar = (transform.right * x + transform.forward * z).normalized;
            walkPhase += planar.magnitude * Time.deltaTime * 9f;
            viewCamera.transform.localPosition = new Vector3(0f, 1.62f + Mathf.Sin(walkPhase) * planar.magnitude * .025f, 0f);
            float speed = baseMoveSpeed + game.SpeedUpgrade * .7f;
            if (Input.GetKey(KeyCode.LeftShift)) speed *= 1.45f;
            if (character.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
            verticalSpeed += gravity * Time.deltaTime;
            character.Move((planar * speed + Vector3.up * verticalSpeed) * Time.deltaTime);

            if (Input.GetKeyDown(KeyCode.E)) game.Interact(viewCamera);
        }
    }
}
