using UnityEngine;

namespace OrchardShift
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private float baseMoveSpeed = 5.0f;
        [SerializeField] private float gravity = -24f;
        private CharacterController character;
        private FarmGame game;
        private float pitch;
        private float verticalSpeed;
        private float walkPhase;
        private FarmVehicle activeVehicle;
        private GameObject toolRoot;
        private GameObject bladeObject;
        private Renderer bladeRenderer;
        private Material bladeSteel;
        private Material bladeGold;
        private readonly Vector3 bladeBaseScale = new Vector3(.012f, .085f, .30f);
        private float swingTime = 1f;
        private int toolLevel;
        private float actionCooldown;
        private float stepPhase;

        public Camera ViewCamera => viewCamera;
        public FarmGame Game => game;
        public bool IsInVehicle => activeVehicle != null;

        public void Initialize(FarmGame owner, Camera cameraToUse)
        {
            game = owner;
            viewCamera = cameraToUse;
            character = GetComponent<CharacterController>();
        }

        /// <summary>Keeps the held tool in sync with the shop: blade grows and turns gold at high levels.</summary>
        public void SetToolLevel(int level)
        {
            toolLevel = Mathf.Clamp(level, 0, 8);
            if (bladeRenderer == null) return;
            bladeRenderer.sharedMaterial = toolLevel >= 5 ? bladeGold : bladeSteel;
            if (bladeObject != null)
                bladeObject.transform.localScale = bladeBaseScale * (1f + toolLevel * .055f);
            if (toolRoot != null)
                toolRoot.transform.localScale = Vector3.one * (1f + toolLevel * .02f);
        }

        /// <summary>Plays the harvest stroke of the held tool.</summary>
        public void SwingTool()
        {
            if (toolRoot != null && toolRoot.activeSelf) swingTime = 0f;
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
            BuildTool();
            if (game != null) game.ApplyCursor();
        }

        /// <summary>Simple sickle assembled from primitives, resting at the bottom-right of the view.</summary>
        private void BuildTool()
        {
            bladeSteel = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.78f, .80f, .83f)
            };
            bladeSteel.SetFloat("_Metallic", .85f);
            bladeSteel.SetFloat("_Smoothness", .55f);
            bladeGold = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.96f, .79f, .35f)
            };
            bladeGold.SetFloat("_Metallic", .7f);
            bladeGold.SetFloat("_Smoothness", .5f);
            var handleMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.37f, .26f, .15f)
            };
            handleMaterial.SetFloat("_Smoothness", .3f);

            toolRoot = new GameObject("Hand tool");
            toolRoot.transform.SetParent(viewCamera != null ? viewCamera.transform : transform, false);
            toolRoot.transform.localPosition = new Vector3(.30f, -.30f, .50f);

            var handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            handle.name = "Sickle handle";
            Destroy(handle.GetComponent<Collider>());
            handle.transform.SetParent(toolRoot.transform, false);
            handle.transform.localPosition = Vector3.zero;
            handle.transform.localRotation = Quaternion.Euler(-24f, -18f, 0f);
            handle.transform.localScale = new Vector3(.03f, .03f, .46f);
            handle.GetComponent<Renderer>().sharedMaterial = handleMaterial;

            bladeObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bladeObject.name = "Sickle blade";
            Destroy(bladeObject.GetComponent<Collider>());
            bladeObject.transform.SetParent(toolRoot.transform, false);
            bladeObject.transform.localPosition = new Vector3(-.03f, .11f, .30f);
            bladeObject.transform.localRotation = Quaternion.Euler(-58f, -40f, 0f);
            bladeObject.transform.localScale = bladeBaseScale;
            bladeRenderer = bladeObject.GetComponent<Renderer>();
            bladeRenderer.sharedMaterial = bladeSteel;

            SetToolLevel(toolLevel);
        }

        private void UpdateTool()
        {
            if (toolRoot == null) return;
            bool show = activeVehicle == null && game != null && !game.InputLocked;
            if (toolRoot.activeSelf != show)
            {
                toolRoot.SetActive(show);
                swingTime = 1f;
                toolRoot.transform.localRotation = Quaternion.identity;
                toolRoot.transform.localPosition = new Vector3(.30f, -.30f, .50f);
            }
            if (!show || swingTime >= 1f) return;
            swingTime += Time.deltaTime / .24f;
            float stroke = Mathf.Sin(Mathf.Clamp01(swingTime) * Mathf.PI);
            toolRoot.transform.localRotation = Quaternion.Euler(-8f - 72f * stroke, 4f * stroke, -4f * stroke);
            toolRoot.transform.localPosition = new Vector3(.30f, -.30f - .06f * stroke, .50f - .12f * stroke);
            if (swingTime >= 1f)
            {
                toolRoot.transform.localRotation = Quaternion.identity;
                toolRoot.transform.localPosition = new Vector3(.30f, -.30f, .50f);
            }
        }

        /// <summary>Swing cadence slows as the tool grows: bigger blade, heavier stroke.</summary>
        private float ActionDelay() => .15f + Mathf.Min(toolLevel, 8) * .035f;

        private void Update()
        {
            if (game == null || character == null) return;
            UpdateTool();

            if (activeVehicle != null)
            {
                if (Input.GetKeyDown(KeyCode.E) && !game.InputLocked)
                {
                    activeVehicle.Exit();
                    return;
                }
                if (game.InputLocked || Cursor.lockState != CursorLockMode.Locked) return;
                float sensitivity = game.Sensitivity;
                activeVehicle.Look(Input.GetAxisRaw("Mouse X") * sensitivity);
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * sensitivity, -55f, 55f);
                viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                return;
            }

            if (game.InputLocked) return;

            float mouseX = Input.GetAxisRaw("Mouse X") * game.Sensitivity;
            float mouseY = Input.GetAxisRaw("Mouse Y") * game.Sensitivity;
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
            if (character.isGrounded && planar.magnitude > .1f)
            {
                stepPhase += Time.deltaTime * (speed / 5f) * 2.2f;
                if (stepPhase >= 1f)
                {
                    stepPhase -= 1f;
                    game.PlayFootstep();
                }
            }
            else stepPhase = .6f;
            if (character.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
            verticalSpeed += gravity * Time.deltaTime;
            character.Move((planar * speed + Vector3.up * verticalSpeed) * Time.deltaTime);

            if (Input.GetKeyDown(KeyCode.E))
            {
                game.Interact(viewCamera, false);
                actionCooldown = ActionDelay();
            }
            else if (Input.GetKey(KeyCode.E))
            {
                actionCooldown -= Time.deltaTime;
                if (actionCooldown <= 0f)
                {
                    game.Interact(viewCamera, true);
                    actionCooldown = ActionDelay();
                }
            }
            else actionCooldown = 0f;
        }
    }
}
