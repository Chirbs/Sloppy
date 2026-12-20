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
        private Vector3 planarVelocity;
        private float bobWeight;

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
            planarVelocity = Vector3.zero;
            bobWeight = 0f;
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
            planarVelocity = Vector3.zero;
            bobWeight = 0f;
            stepPhase = 0f;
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

            var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Sickle handle";
            Destroy(handle.GetComponent<Collider>());
            handle.transform.SetParent(toolRoot.transform, false);
            handle.transform.localPosition = Vector3.zero;
            handle.transform.localRotation = Quaternion.Euler(66f, -18f, 0f);
            handle.transform.localScale = new Vector3(.035f, .23f, .035f);
            handle.GetComponent<Renderer>().sharedMaterial = handleMaterial;

            bladeObject = new GameObject("Sickle blade");
            bladeObject.AddComponent<MeshFilter>().sharedMesh = BuildBladeMesh();
            bladeObject.AddComponent<MeshRenderer>();
            bladeObject.name = "Sickle blade";
            bladeObject.transform.SetParent(toolRoot.transform, false);
            bladeObject.transform.localPosition = new Vector3(-.03f, .11f, .30f);
            bladeObject.transform.localRotation = Quaternion.Euler(-58f, -40f, 0f);
            bladeObject.transform.localScale = bladeBaseScale;
            bladeRenderer = bladeObject.GetComponent<Renderer>();
            bladeRenderer.sharedMaterial = bladeSteel;

            SetToolLevel(toolLevel);
        }

        // Curved tapered strip rather than a rectangular block. Double-sided because the
        // thin blade is seen from either side during the harvest animation.
        private static Mesh BuildBladeMesh()
        {
            const int segments = 16;
            int sideVertices = (segments + 1) * 2;
            var vertices = new Vector3[sideVertices * 2];
            var triangles = new int[segments * 12];
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = t * 2.15f;
                float centerY = Mathf.Sin(angle) * .65f;
                float centerZ = (1f - Mathf.Cos(angle)) * .48f;
                float width = .18f * (1f - t) + .005f;
                float ny = -Mathf.Sin(angle);
                float nz = Mathf.Cos(angle);
                vertices[i * 2] = new Vector3(0f, centerY + ny * width, centerZ + nz * width);
                vertices[i * 2 + 1] = new Vector3(0f, centerY - ny * width, centerZ - nz * width);
                vertices[sideVertices + i * 2] = vertices[i * 2];
                vertices[sideVertices + i * 2 + 1] = vertices[i * 2 + 1];
                if (i == segments) continue;
                int v = i * 2, k = i * 12;
                triangles[k] = v; triangles[k + 1] = v + 2; triangles[k + 2] = v + 1;
                triangles[k + 3] = v + 1; triangles[k + 4] = v + 2; triangles[k + 5] = v + 3;
                triangles[k + 6] = sideVertices + v + 1; triangles[k + 7] = sideVertices + v + 2; triangles[k + 8] = sideVertices + v;
                triangles[k + 9] = sideVertices + v + 3; triangles[k + 10] = sideVertices + v + 2; triangles[k + 11] = sideVertices + v + 1;
            }
            var mesh = new Mesh { name = "Curved sickle blade" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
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

            if (game.InputLocked || Cursor.lockState != CursorLockMode.Locked)
            {
                planarVelocity = Vector3.zero;
                bobWeight = 0f;
                stepPhase = 0f;
                viewCamera.transform.localPosition = new Vector3(0f, 1.62f, 0f);
                return;
            }

            float mouseX = Input.GetAxisRaw("Mouse X") * game.Sensitivity;
            float mouseY = Input.GetAxisRaw("Mouse Y") * game.Sensitivity;
            transform.Rotate(Vector3.up * mouseX);
            pitch = Mathf.Clamp(pitch - mouseY, -82f, 82f);
            viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            float x = Input.GetAxisRaw("Horizontal");
            float z = Input.GetAxisRaw("Vertical");
            Vector3 input = Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f);
            Vector3 direction = transform.TransformDirection(input);
            float speed = baseMoveSpeed + game.SpeedUpgrade * .7f;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) speed *= 1.45f;
            float acceleration = input.sqrMagnitude > .001f ? 18f : 24f;
            planarVelocity = Vector3.MoveTowards(planarVelocity, direction * speed, acceleration * Time.deltaTime);
            if (character.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
            verticalSpeed += gravity * Time.deltaTime;
            Vector3 before = transform.position;
            character.Move((planarVelocity + Vector3.up * verticalSpeed) * Time.deltaTime);
            Vector3 displacement = transform.position - before;
            displacement.y = 0f;
            float distance = displacement.magnitude;
            bool walking = character.isGrounded && distance > .0001f;
            float actualSpeed = Time.deltaTime > 0f ? distance / Time.deltaTime : 0f;
            bobWeight = Mathf.MoveTowards(bobWeight, walking ? Mathf.Clamp01(actualSpeed / baseMoveSpeed) : 0f, Time.deltaTime * 5f);
            walkPhase += distance * 3.8f;
            viewCamera.transform.localPosition = new Vector3(0f, 1.62f + Mathf.Sin(walkPhase * 2f) * bobWeight * .012f, 0f);
            if (walking)
            {
                stepPhase += distance;
                if (stepPhase >= 2.3f)
                {
                    stepPhase -= 2.3f;
                    game.PlayFootstep();
                }
            }
            else stepPhase = 0f;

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
