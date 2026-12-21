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
        private GameObject consoleObject;
        private Renderer gaugeRenderer;
        private Material gaugeSteel;
        private Material gaugeGold;
        private Material gaugeFace;
        private float swingTime = 1f;
        private int toolLevel;
        private float actionCooldown;
        private float stepPhase;
        private Vector3 planarVelocity;
        private float bobWeight;
        private Vector2 lastMouseDelta;
        private Vector2 toolSway;
        private float cameraRoll;
        private readonly Vector3 toolBasePosition = new Vector3(0f, -.38f, .52f);

        public Camera ViewCamera => viewCamera;
        public FarmGame Game => game;
        public bool IsInVehicle => activeVehicle != null;

        public void Initialize(FarmGame owner, Camera cameraToUse)
        {
            game = owner;
            viewCamera = cameraToUse;
            character = GetComponent<CharacterController>();
        }

        /// <summary>Keeps the held rig in sync with the shop: console grows and its gauge turns gold at high levels.</summary>
        public void SetToolLevel(int level)
        {
            toolLevel = Mathf.Clamp(level, 0, 8);
            if (gaugeRenderer != null)
                gaugeRenderer.sharedMaterial = toolLevel >= 5 ? gaugeGold : gaugeSteel;
            if (consoleObject != null)
                consoleObject.transform.localScale = Vector3.one * (1f + toolLevel * .04f);
            if (toolRoot != null)
                toolRoot.transform.localScale = Vector3.one * (1f + toolLevel * .015f);
        }

        /// <summary>Plays the harvest jolt of the held rig.</summary>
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

        public void ExitVehicle(Vector3 worldPosition, Quaternion facing)
        {
            transform.SetParent(null, true);
            transform.position = worldPosition;
            transform.rotation = facing;
            character.enabled = true;
            activeVehicle = null;
            verticalSpeed = 0f;
            planarVelocity = Vector3.zero;
            bobWeight = 0f;
            stepPhase = 0f;
            pitch = 0f;
            cameraRoll = 0f;
            viewCamera.transform.localRotation = Quaternion.identity;
        }

        /// <summary>Backward-compatible exit facing world north.</summary>
        public void ExitVehicle(Vector3 worldPosition) => ExitVehicle(worldPosition, Quaternion.identity);

        private void Start()
        {
            character ??= GetComponent<CharacterController>();
            BuildTool();
            if (game != null) game.ApplyCursor();
        }

        /// <summary>
        /// Header handlebar rig with gloved hands, as in the reference panels:
        /// a steel bar across the lower frame, rubber grips, a central console
        /// with gauges and a red kill switch, and two hands wrapped around the
        /// grips with forearms running out of frame.
        /// </summary>
        private void BuildTool()
        {
            var steel = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.32f, .33f, .35f)
            };
            steel.SetFloat("_Metallic", .85f);
            steel.SetFloat("_Smoothness", .55f);
            var darkSteel = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.16f, .16f, .17f)
            };
            darkSteel.SetFloat("_Metallic", .6f);
            darkSteel.SetFloat("_Smoothness", .4f);
            var rubber = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.08f, .08f, .09f)
            };
            rubber.SetFloat("_Smoothness", .15f);
            var glove = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.62f, .48f, .32f)
            };
            glove.SetFloat("_Smoothness", .35f);
            var skin = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.82f, .60f, .44f)
            };
            skin.SetFloat("_Smoothness", .5f);
            var redButton = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.75f, .12f, .10f)
            };
            redButton.SetFloat("_Smoothness", .3f);
            gaugeSteel = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.78f, .80f, .83f)
            };
            gaugeSteel.SetFloat("_Metallic", .85f);
            gaugeSteel.SetFloat("_Smoothness", .55f);
            gaugeGold = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.96f, .79f, .35f)
            };
            gaugeGold.SetFloat("_Metallic", .7f);
            gaugeGold.SetFloat("_Smoothness", .5f);
            gaugeFace = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(.10f, .12f, .10f)
            };
            gaugeFace.SetFloat("_Smoothness", .2f);

            toolRoot = new GameObject("Header handlebar rig");
            toolRoot.transform.SetParent(viewCamera != null ? viewCamera.transform : transform, false);
            toolRoot.transform.localPosition = toolBasePosition;

            // Handlebar tube across the lower frame.
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bar.name = "Handlebar";
            Destroy(bar.GetComponent<Collider>());
            bar.transform.SetParent(toolRoot.transform, false);
            bar.transform.localPosition = new Vector3(0f, .02f, 0f);
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            bar.transform.localScale = new Vector3(.016f, .62f, .016f);
            bar.GetComponent<Renderer>().sharedMaterial = steel;

            // Rubber grips at both ends.
            foreach (float side in new[] { -1f, 1f })
            {
                var grip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                grip.name = "Rubber grip";
                Destroy(grip.GetComponent<Collider>());
                grip.transform.SetParent(toolRoot.transform, false);
                grip.transform.localPosition = new Vector3(side * .27f, .02f, 0f);
                grip.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                grip.transform.localScale = new Vector3(.024f, .13f, .024f);
                grip.GetComponent<Renderer>().sharedMaterial = rubber;
            }

            // Central console with twin gauges and the red kill switch.
            consoleObject = new GameObject("Rig console");
            consoleObject.transform.SetParent(toolRoot.transform, false);
            consoleObject.transform.localPosition = new Vector3(0f, .015f, .01f);
            var housing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            housing.name = "Console housing";
            Destroy(housing.GetComponent<Collider>());
            housing.transform.SetParent(consoleObject.transform, false);
            housing.transform.localPosition = Vector3.zero;
            housing.transform.localScale = new Vector3(.24f, .11f, .13f);
            housing.GetComponent<Renderer>().sharedMaterial = darkSteel;
            foreach (float gaugeX in new[] { -.06f, .06f })
            {
                var gauge = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                gauge.name = "Console gauge";
                Destroy(gauge.GetComponent<Collider>());
                gauge.transform.SetParent(consoleObject.transform, false);
                gauge.transform.localPosition = new Vector3(gaugeX, .02f, .07f);
                gauge.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                gauge.transform.localScale = new Vector3(.035f, .02f, .035f);
                gauge.GetComponent<Renderer>().sharedMaterial = gaugeFace;
                if (Mathf.Abs(gaugeX + .06f) < .001f)
                {
                    gaugeRenderer = gauge.GetComponent<Renderer>();
                    gaugeRenderer.sharedMaterial = gaugeSteel;
                }
            }
            var killSwitch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            killSwitch.name = "Red kill switch";
            Destroy(killSwitch.GetComponent<Collider>());
            killSwitch.transform.SetParent(consoleObject.transform, false);
            killSwitch.transform.localPosition = new Vector3(.10f, -.02f, .07f);
            killSwitch.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            killSwitch.transform.localScale = new Vector3(.016f, .02f, .016f);
            killSwitch.GetComponent<Renderer>().sharedMaterial = redButton;
            var lever = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lever.name = "Throttle lever";
            Destroy(lever.GetComponent<Collider>());
            lever.transform.SetParent(consoleObject.transform, false);
            lever.transform.localPosition = new Vector3(-.10f, -.03f, .05f);
            lever.transform.localScale = new Vector3(.02f, .07f, .02f);
            lever.GetComponent<Renderer>().sharedMaterial = steel;

            // Gloved hands wrapped around the grips, forearms out of frame.
            foreach (float side in new[] { -1f, 1f })
            {
                var hand = new GameObject(side < 0f ? "Left gloved hand" : "Right gloved hand");
                hand.transform.SetParent(toolRoot.transform, false);
                hand.transform.localPosition = new Vector3(side * .27f, .015f, .035f);
                var palm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                palm.name = "Palm";
                Destroy(palm.GetComponent<Collider>());
                palm.transform.SetParent(hand.transform, false);
                palm.transform.localPosition = new Vector3(0f, 0f, .01f);
                palm.transform.localScale = new Vector3(.085f, .035f, .11f);
                palm.GetComponent<Renderer>().sharedMaterial = glove;
                for (int finger = 0; finger < 4; finger++)
                {
                    var digit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    digit.name = "Finger";
                    Destroy(digit.GetComponent<Collider>());
                    digit.transform.SetParent(hand.transform, false);
                    digit.transform.localPosition = new Vector3(-.03f + finger * .02f, -.015f, .055f);
                    digit.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    digit.transform.localScale = new Vector3(.008f, .045f, .008f);
                    digit.GetComponent<Renderer>().sharedMaterial = glove;
                }
                var forearm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                forearm.name = "Forearm";
                Destroy(forearm.GetComponent<Collider>());
                forearm.transform.SetParent(hand.transform, false);
                forearm.transform.localPosition = new Vector3(side * .03f, -.10f, -.10f);
                forearm.transform.localRotation = Quaternion.Euler(52f, 0f, side * 12f);
                forearm.transform.localScale = new Vector3(.038f, .30f, .038f);
                forearm.GetComponent<Renderer>().sharedMaterial = skin;
                var cuff = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cuff.name = "Glove cuff";
                Destroy(cuff.GetComponent<Collider>());
                cuff.transform.SetParent(hand.transform, false);
                cuff.transform.localPosition = new Vector3(side * .015f, -.045f, -.045f);
                cuff.transform.localRotation = Quaternion.Euler(52f, 0f, side * 12f);
                cuff.transform.localScale = new Vector3(.045f, .07f, .045f);
                cuff.GetComponent<Renderer>().sharedMaterial = glove;
            }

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
                toolRoot.transform.localPosition = toolBasePosition;
            }
            if (!show) return;
            // Procedural sway: the rig lags behind fast mouse turns and breathes
            // gently at rest, like a held handlebar.
            toolSway = Vector2.Lerp(toolSway, lastMouseDelta, Time.deltaTime * 9f);
            lastMouseDelta = Vector2.Lerp(lastMouseDelta, Vector2.zero, Time.deltaTime * 7f);
            float breathe = Mathf.Sin(Time.time * 1.4f) * .004f;
            float recoil = 0f;
            if (swingTime < 1f)
            {
                swingTime += Time.deltaTime / .24f;
                recoil = Mathf.Sin(Mathf.Clamp01(swingTime) * Mathf.PI);
            }
            float bob = Mathf.Sin(walkPhase * 2f) * bobWeight * .010f;
            toolRoot.transform.localRotation = Quaternion.Euler(
                -6f - 26f * recoil + toolSway.y * .35f,
                toolSway.x * .30f,
                -2f * recoil + toolSway.x * .18f);
            toolRoot.transform.localPosition = toolBasePosition + new Vector3(
                toolSway.x * .006f,
                breathe + bob - .035f * recoil,
                -.05f * recoil);
        }

        /// <summary>Swing cadence slows as the tool grows: bigger rig, heavier stroke.</summary>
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
                float yawDelta = Input.GetAxisRaw("Mouse X") * sensitivity;
                activeVehicle.Look(yawDelta);
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * sensitivity, -55f, 55f);
                lastMouseDelta = new Vector2(yawDelta, Input.GetAxisRaw("Mouse Y") * sensitivity);
                viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                return;
            }

            if (game.InputLocked || Cursor.lockState != CursorLockMode.Locked)
            {
                planarVelocity = Vector3.zero;
                bobWeight = 0f;
                stepPhase = 0f;
                cameraRoll = 0f;
                viewCamera.transform.localPosition = new Vector3(0f, 1.62f, 0f);
                viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                return;
            }

            float mouseX = Input.GetAxisRaw("Mouse X") * game.Sensitivity;
            float mouseY = Input.GetAxisRaw("Mouse Y") * game.Sensitivity;
            lastMouseDelta = new Vector2(mouseX, mouseY);
            transform.Rotate(Vector3.up * mouseX);
            pitch = Mathf.Clamp(pitch - mouseY, -82f, 82f);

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
            // Subtle bodycam roll: lean into strafes and sway with the stride.
            float targetRoll = -x * 1.6f + Mathf.Sin(walkPhase) * bobWeight * .5f;
            cameraRoll = Mathf.Lerp(cameraRoll, targetRoll, Time.deltaTime * 6f);
            viewCamera.transform.localPosition = new Vector3(0f, 1.62f + Mathf.Sin(walkPhase * 2f) * bobWeight * .012f, 0f);
            viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, cameraRoll);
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
