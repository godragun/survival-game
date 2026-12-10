using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// First-person controller that works with Unity 6 Input System and legacy input.
    /// Tracks last safe grounded shore position for clean hazard respawn.
    /// Ultra-smooth FOV, head-bob, coyote jump, and landing settle for competition polish.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonPlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CharacterController characterController;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private Camera playerCamera;

        [Header("Move")]
        [SerializeField] private float walkSpeed = 6.5f;
        [SerializeField] private float sprintSpeed = 10f;
        [SerializeField] private float jumpHeight = 1.4f;
        [SerializeField] private float gravity = -28f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;

        [Header("Look")]
        [SerializeField] private float mouseSensitivity = 0.22f;
        [SerializeField] private float minPitch = -85f;
        [SerializeField] private float maxPitch = 85f;

        [Header("Camera Feel")]
        [SerializeField] private float baseFov = 72f;
        [SerializeField] private float sprintFov = 80f;
        [SerializeField] private float fovLerpSpeed = 9f;
        [SerializeField] private float landDipAmount = 0.085f;
        [SerializeField] private float landDipRecover = 11f;

        [Header("Safe Ground Tracking")]
        [SerializeField] private float safeMinElevation = 0.65f;

        [Header("Footsteps (optional)")]
        [SerializeField] private AudioClip[] footstepClips;
        [SerializeField] private float walkStepInterval = 0.48f;
        [SerializeField] private float sprintStepInterval = 0.33f;

        [Header("Stamina")]
        [SerializeField] private float staminaDrainPerSecond = 0.22f;
        [SerializeField] private float staminaRecoverPerSecond = 0.30f;

        private float pitch;
        private Vector3 velocity;
        private bool cursorLocked = true;
        private Vector3 lastSafePosition;
        private bool hasSafeGround;
        private float stepTimer;
        private int stepIndex;
        private AudioSource stepAudio;
        private Light flashlight;
        private Vector3 currentHorizontalVel;
        private Vector3 cameraRecoil;
        private float bobTimer;
        private float stamina01 = 1f;
        private bool sprintExhausted;
        private float coyoteTimer;
        private float jumpBufferTimer;
        private bool wasGrounded = true;
        private float landDip;
        private float cameraBaseLocalY;
        private Vector3 bobOffset;
        private bool inBoat;
        private bool inHorse;
        private WildAnimalAI mountedHorse;
        private float strafeTilt;
        private bool wasInWater;
        private float waterRippleTimer;
        private float sprintDustTimer;
        private DragonAwarenessSystem cachedDragonAwareness;
        private float nextAwarenessLookupTime;
        private PlayerHealth cachedHealth;
        private Vector2 smoothedLook;
        private float crouchOffsetY;
        private bool crouching;

        public bool IsCursorLocked => cursorLocked;
        public bool HasSafeGround => hasSafeGround;
        public Vector3 LastSafePosition => lastSafePosition;
        public float Stamina01 => stamina01;
        public bool IsInBoat => inBoat;
        public bool IsInHorse => inHorse;
        public bool IsCrouching => crouching;
        public WildAnimalAI MountedHorse => mountedHorse;
        public bool IsDead => cachedHealth != null && cachedHealth.IsDead;

        public void SetLookAngles(float yawDegrees, float pitchDegrees)
        {
            transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            pitch = Mathf.Clamp(pitchDegrees, minPitch, maxPitch);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }

        private DragonAwarenessSystem GetDragonAwarenessCached()
        {
            if (cachedDragonAwareness == null && Time.unscaledTime >= nextAwarenessLookupTime)
            {
                nextAwarenessLookupTime = Time.unscaledTime + 1.0f;
                cachedDragonAwareness = FindAnyObjectByType<DragonAwarenessSystem>();
            }
            return cachedDragonAwareness;
        }

        public bool TryConsumeStamina(float amount01)
        {
            if (amount01 <= 0f) return true;
            if (stamina01 < amount01 * 0.8f)
            {
                return false;
            }

            stamina01 = Mathf.Max(0f, stamina01 - amount01);
            if (stamina01 <= 0.01f)
            {
                sprintExhausted = true;
            }

            return true;
        }

        public void AddForwardImpulse(float distance)
        {
            if (inBoat || characterController == null || !characterController.enabled) return;
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.001f)
            {
                characterController.Move(fwd.normalized * Mathf.Clamp(distance, 0f, 1.5f));
            }
        }

        public void SetBoatRiding(bool riding)
        {
            inBoat = riding;
            if (riding)
            {
                velocity = Vector3.zero;
                currentHorizontalVel = Vector3.zero;
            }
        }

        public void SetHorseRiding(bool riding, WildAnimalAI horse = null)
        {
            inHorse = riding;
            mountedHorse = riding ? horse : null;
            if (riding)
            {
                velocity = Vector3.zero;
                currentHorizontalVel = Vector3.zero;
            }
        }

        private void Awake()
        {
            if (characterController == null)
            {
                characterController = GetComponent<CharacterController>();
            }

            if (cameraPivot == null)
            {
                Transform found = transform.Find("CameraPivot");
                if (found != null)
                {
                    cameraPivot = found;
                }
            }

            if (playerCamera == null && cameraPivot != null)
            {
                playerCamera = cameraPivot.GetComponentInChildren<Camera>(true);
            }

            if (characterController != null)
            {
                characterController.enabled = true;
                characterController.minMoveDistance = 0f;
                characterController.skinWidth = 0.08f;
                characterController.stepOffset = 0.52f;
                characterController.slopeLimit = 55f;
            }

            lastSafePosition = transform.position;
            hasSafeGround = true;

            cachedHealth = GetComponent<PlayerHealth>() ?? gameObject.AddComponent<PlayerHealth>();
            if (GetComponent<FirearmController>() == null)
            {
                gameObject.AddComponent<FirearmController>();
            }
            if (GetComponent<FishingRodController>() == null)
            {
                gameObject.AddComponent<FishingRodController>();
            }
            if (Application.targetFrameRate <= 0 || Application.targetFrameRate < 60)
            {
                Application.targetFrameRate = 120;
            }
            Time.fixedDeltaTime = 1f / 60f;
            CampaignStoryManager.EnsureInScene();
            CampaignSaveManager.EnsureInScene();

            if (playerCamera != null)
            {
                cameraBaseLocalY = playerCamera.transform.localPosition.y;
                playerCamera.fieldOfView = baseFov;

                Transform existingLight = playerCamera.transform.Find("SurvivorFlashlight");
                if (existingLight != null)
                {
                    flashlight = existingLight.GetComponent<Light>();
                }
                else
                {
                    GameObject lightGo = new GameObject("SurvivorFlashlight");
                    lightGo.transform.SetParent(playerCamera.transform, false);
                    lightGo.transform.localPosition = new Vector3(0.18f, -0.14f, 0.25f);
                    flashlight = lightGo.AddComponent<Light>();
                    flashlight.type = LightType.Spot;
                    flashlight.color = new Color(1f, 0.94f, 0.80f);
                    flashlight.range = 28f;
                    flashlight.spotAngle = 52f;
                    flashlight.intensity = 5.5f;
                    flashlight.shadows = LightShadows.None;
                    flashlight.enabled = false;
                }
            }

            if (QualitySettings.shadowDistance > 85f)
            {
                QualitySettings.shadowDistance = 85f;
            }

            stepAudio = GetComponent<AudioSource>();
            if (stepAudio == null && footstepClips != null && footstepClips.Length > 0)
            {
                stepAudio = gameObject.AddComponent<AudioSource>();
                stepAudio.playOnAwake = false;
                stepAudio.spatialBlend = 0f;
                stepAudio.volume = 0.35f;
            }

            Time.timeScale = 1f;
        }

        public void SetFootstepClips(AudioClip[] clips)
        {
            footstepClips = clips;
        }

        private void OnEnable()
        {
            LockCursor(true);
        }

        private void Start()
        {
            Time.timeScale = 1f;
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Cinematic)
            {
                GameStateManager.Instance.SetState(GameState.Exploring);
            }

            LockCursor(true);
        }

        private void Update()
        {
            if (GameStateManager.Instance == null || GameStateManager.Instance.IsExploring ||
                GameStateManager.Instance.CurrentState == GameState.SignalTransmitting)
            {
                if (Time.timeScale < 0.01f)
                {
                    Time.timeScale = 1f;
                }
            }

            bool allowGameplay = GameStateManager.Instance == null || GameStateManager.Instance.IsGameplayInputAllowed;
            if (allowGameplay)
            {
                cursorLocked = (Cursor.lockState == CursorLockMode.Locked);
            }

            HandleCursorToggle();

            if (!allowGameplay)
            {
                return;
            }

            if (cursorLocked)
            {
                Look();
            }

            if (!inBoat && !inHorse)
            {
                Move();
                TrackSafeGround();
            }

            HandleFlashlightToggle();
            UpdateCameraFeel();
        }

        private void UpdateCameraFeel()
        {
            if (playerCamera == null) return;

            bool sprinting = !inHorse && ReadSprint() && currentHorizontalVel.magnitude > 0.6f && stamina01 > 0.01f && !sprintExhausted;
            bool horseGallop = inHorse && mountedHorse != null && mountedHorse.IsGalloping;
            float targetFov = inBoat ? baseFov + 5f : ((sprinting || horseGallop) ? sprintFov : baseFov);
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, Time.deltaTime * fovLerpSpeed);

            float targetTilt = 0f;
            if (!inBoat && !inHorse)
            {
                Vector2 moveIn = ReadMoveInput();
                targetTilt = -moveIn.x * (sprinting ? 1.85f : 1.15f);
            }
            strafeTilt = Mathf.Lerp(strafeTilt, targetTilt, Time.deltaTime * 9.5f);

            landDip = Mathf.MoveTowards(landDip, 0f, landDipRecover * Time.deltaTime);
            float targetCrouchY = (!inBoat && !inHorse && crouching) ? -0.52f : 0f;
            crouchOffsetY = Mathf.Lerp(crouchOffsetY, targetCrouchY, Time.deltaTime * 11f);
            Vector3 local = bobOffset;
            local.y += cameraBaseLocalY - landDip + crouchOffsetY;
            playerCamera.transform.localPosition = Vector3.Lerp(playerCamera.transform.localPosition, local, Time.deltaTime * 16f);
        }

        private void HandleFlashlightToggle()
        {
            if (flashlight == null) return;
            bool pressedT = Input.GetKeyDown(KeyCode.T);
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame) pressedT = true;
#endif
            if (pressedT)
            {
                flashlight.enabled = !flashlight.enabled;
                ProceduralSfx.PlayAtPoint("minigame_tick", transform.position, 0.4f);
            }
        }

        private void TrackSafeGround()
        {
            if (characterController != null && characterController.isGrounded && transform.position.y >= safeMinElevation)
            {
                lastSafePosition = transform.position + Vector3.up * 0.15f;
                hasSafeGround = true;
            }
        }

        private void HandleCursorToggle()
        {
            bool pressedEsc = false;
            bool pressedClick = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                pressedEsc = true;
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                pressedClick = true;
            }
#endif
            if (!pressedEsc && Input.GetKeyDown(KeyCode.Escape))
            {
                pressedEsc = true;
            }

            if (!pressedClick && Input.GetMouseButtonDown(0))
            {
                pressedClick = true;
            }

            // Esc is owned by GameStateManager for Pause/Resume — avoid double-handling here.
            if (pressedEsc)
            {
                return;
            }

            bool allowGameplay = GameStateManager.Instance == null || GameStateManager.Instance.IsGameplayInputAllowed;
            if (!allowGameplay)
            {
                return;
            }

            if (pressedClick && !cursorLocked)
            {
                LockCursor(true);
            }
        }

        private void LockCursor(bool locked)
        {
            cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void Look()
        {
            if (cameraPivot == null)
            {
                return;
            }

            float mx = 0f;
            float my = 0f;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                mx = delta.x * mouseSensitivity;
                my = delta.y * mouseSensitivity;
            }
#endif

            if (Mathf.Approximately(mx, 0f) && Mathf.Approximately(my, 0f))
            {
                mx = Input.GetAxisRaw("Mouse X") * mouseSensitivity * 10f;
                my = Input.GetAxisRaw("Mouse Y") * mouseSensitivity * 10f;
            }

            // Ultra-smooth sub-frame look filter without perceptible input lag
            smoothedLook = Vector2.Lerp(smoothedLook, new Vector2(mx, my), Mathf.Clamp01(Time.unscaledDeltaTime * 42f));
            transform.Rotate(0f, smoothedLook.x, 0f, Space.Self);
            pitch = Mathf.Clamp(pitch - smoothedLook.y, minPitch, maxPitch);

            if (cameraRecoil.sqrMagnitude > 0.0001f)
            {
                cameraRecoil = Vector3.Lerp(cameraRecoil, Vector3.zero, Time.unscaledDeltaTime * 16f);
            }

            cameraPivot.localRotation = Quaternion.Euler(
                Mathf.Clamp(pitch + cameraRecoil.x, minPitch, maxPitch),
                cameraRecoil.y,
                cameraRecoil.z + strafeTilt);
        }

        public void AddCameraImpulse(float pitchKick, float yawKick, float rollKick = 0f)
        {
            cameraRecoil += new Vector3(pitchKick, yawKick, rollKick);
            cameraRecoil.x = Mathf.Clamp(cameraRecoil.x, -6f, 6f);
            cameraRecoil.y = Mathf.Clamp(cameraRecoil.y, -4f, 4f);
            cameraRecoil.z = Mathf.Clamp(cameraRecoil.z, -5f, 5f);
        }

        private void Move()
        {
            if (characterController == null || !characterController.enabled)
            {
                return;
            }

            bool grounded = characterController.isGrounded;
            bool inWater = transform.position.y < -0.10f;

            if (grounded)
            {
                coyoteTimer = coyoteTime;
            }
            else
            {
                coyoteTimer -= Time.deltaTime;
            }

            if (ReadJump())
            {
                jumpBufferTimer = jumpBufferTime;
            }
            else
            {
                jumpBufferTimer -= Time.deltaTime;
            }

            // Landing settle + dust / water splash VFX
            if (grounded && !wasGrounded && velocity.y < -2.5f)
            {
                float impact = Mathf.InverseLerp(-2.5f, -14f, velocity.y);
                landDip = Mathf.Lerp(0.035f, landDipAmount, impact);
                AddCameraImpulse(-0.55f * impact, 0f, Random.Range(-0.25f, 0.25f) * impact);
                ProceduralSfx.PlayAtPoint("minigame_tick", transform.position, 0.22f + impact * 0.25f);
                if (transform.position.y < 0.05f)
                {
                    ProceduralVfxFactory.SpawnWaterSplash(new Vector3(transform.position.x, 0f, transform.position.z), 0.75f + impact * 0.6f);
                }
                else
                {
                    ProceduralVfxFactory.SpawnFootstepDust(transform.position, heavy: impact > 0.35f);
                }
            }

            if (inWater && !wasInWater)
            {
                ProceduralVfxFactory.SpawnWaterSplash(new Vector3(transform.position.x, 0f, transform.position.z), 1.15f);
                ProceduralSfx.PlayAtPoint("minigame_tick", transform.position, 0.4f);
            }
            wasInWater = inWater;

            wasGrounded = grounded;

            if (grounded && velocity.y < 0f)
            {
                velocity.y = -2f;
            }

            Vector2 moveInput = ReadMoveInput();
            crouching = !inWater && ReadCrouch();
            bool wantSprint = !crouching && ReadSprint() && !inWater && moveInput.sqrMagnitude > 0.05f;
            if (sprintExhausted && stamina01 >= 0.25f)
            {
                sprintExhausted = false;
            }

            bool sprint = wantSprint && !sprintExhausted && stamina01 > 0.01f;
            if (sprint)
            {
                stamina01 = Mathf.Max(0f, stamina01 - staminaDrainPerSecond * Time.deltaTime);
                if (stamina01 <= 0.01f)
                {
                    sprintExhausted = true;
                }
            }
            else if (inWater && (moveInput.sqrMagnitude > 0.05f || ReadJumpHeld()))
            {
                // Swimming / treading water drains Stamina (MP)
                stamina01 = Mathf.Max(0f, stamina01 - 0.16f * Time.deltaTime);
                if (stamina01 <= 0.01f)
                {
                    sprintExhausted = true;
                }
            }
            else if (stamina01 < 1f)
            {
                stamina01 = Mathf.Min(1f, stamina01 + staminaRecoverPerSecond * Time.deltaTime);
            }

            float speed = inWater ? walkSpeed * 0.44f : (crouching ? walkSpeed * 0.55f : (sprint ? sprintSpeed : walkSpeed));
            Vector3 move = (transform.right * moveInput.x) + (transform.forward * moveInput.y);
            if (move.sqrMagnitude > 1f)
            {
                move.Normalize();
            }

            // Smooth horizontal acceleration & deceleration for fluid movement
            Vector3 desiredVel = move * speed;
            float accelRate = move.sqrMagnitude > 0.01f ? (grounded || inWater ? 38f : 10f) : 32f;
            currentHorizontalVel = Vector3.MoveTowards(currentHorizontalVel, desiredVel, accelRate * Time.deltaTime);

            // Soft ledge assist — nudge along walls instead of snagging on small edges
            Vector3 horizontalStep = currentHorizontalVel * Time.deltaTime;
            if (horizontalStep.sqrMagnitude > 0.00001f)
            {
                Vector3 probeOrigin = transform.position + Vector3.up * 0.35f;
                if (Physics.SphereCast(probeOrigin, 0.22f, horizontalStep.normalized, out RaycastHit wallHit,
                        horizontalStep.magnitude + 0.08f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!(wallHit.collider is TerrainCollider) &&
                        wallHit.normal.y < 0.45f &&
                        !wallHit.collider.transform.IsChildOf(transform))
                    {
                        Vector3 slide = Vector3.ProjectOnPlane(currentHorizontalVel, wallHit.normal);
                        slide.y = 0f;
                        currentHorizontalVel = Vector3.MoveTowards(currentHorizontalVel, slide, 55f * Time.deltaTime);
                        horizontalStep = currentHorizontalVel * Time.deltaTime;
                    }
                }
            }

            characterController.Move(horizontalStep);

            // Subtle natural head-bob while moving on land or water
            float horzMag = currentHorizontalVel.magnitude;
            if ((grounded || inWater) && horzMag > 0.35f)
            {
                bobTimer += Time.deltaTime * (inWater ? 4.5f : (sprint ? 12.5f : 8.5f));
                float amp = inWater ? 0.032f : (sprint ? 0.042f : 0.024f);
                bobOffset = new Vector3(Mathf.Cos(bobTimer * 0.5f) * amp * 0.6f, Mathf.Sin(bobTimer) * amp, 0f);
            }
            else
            {
                bobOffset = Vector3.Lerp(bobOffset, Vector3.zero, Time.deltaTime * 12f);
            }

            if (inWater)
            {
                // Prevent dolphin-jumping across ocean between islands:
                // Only tread near water surface (y <= -0.18) while costing stamina; climb out only onto shallow shore/docks.
                bool nearShoreOrDock = false;
                Terrain activeT = Terrain.activeTerrain;
                if (activeT != null)
                {
                    float groundH = activeT.SampleHeight(transform.position) + activeT.transform.position.y;
                    if (groundH >= -0.55f) nearShoreOrDock = true;
                }
                if (!nearShoreOrDock && Physics.Raycast(transform.position + Vector3.up * 0.25f, Vector3.down, out RaycastHit dockHit, 1.35f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!(dockHit.collider is TerrainCollider)) nearShoreOrDock = true;
                }

                if ((jumpBufferTimer > 0f || ReadJumpHeld()) && stamina01 > 0.04f)
                {
                    if (nearShoreOrDock)
                    {
                        velocity.y = 4.0f;
                    }
                    else
                    {
                        velocity.y = transform.position.y < -0.22f ? 1.5f : -0.1f;
                    }
                    jumpBufferTimer = 0f;
                }
                else
                {
                    velocity.y = Mathf.MoveTowards(velocity.y, -1.15f, 10f * Time.deltaTime);
                }
            }
            else
            {
                if (jumpBufferTimer > 0f && coyoteTimer > 0f)
                {
                    if (!sprintExhausted && TryConsumeStamina(0.16f))
                    {
                        velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                        jumpBufferTimer = 0f;
                        coyoteTimer = 0f;
                        ProceduralVfxFactory.SpawnFootstepDust(transform.position, heavy: false);
                        if (DungeonLevelManager.Instance != null && DungeonLevelManager.Instance.IsPlayerInsideDungeon)
                        {
                            GetDragonAwarenessCached()?.ReportNoise(transform.position, 0.18f);
                        }
                    }
                    else
                    {
                        jumpBufferTimer = 0f;
                        FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Low Stamina / MP — cannot jump!", 1.3f);
                    }
                }

                velocity.y += gravity * Time.deltaTime;
            }

            characterController.Move(velocity * Time.deltaTime);

            if (grounded && move.sqrMagnitude > 0.05f)
            {
                if (DungeonLevelManager.Instance != null && DungeonLevelManager.Instance.IsPlayerInsideDungeon)
                {
                    float rate = crouching ? 0.008f : (sprint ? 0.28f : 0.035f);
                    GetDragonAwarenessCached()?.ReportNoise(transform.position, rate * Time.deltaTime);
                }

                if (footstepClips != null && footstepClips.Length > 0)
                {
                    stepTimer -= Time.deltaTime;
                    if (stepTimer <= 0f)
                    {
                        stepTimer = sprint ? sprintStepInterval : walkStepInterval;
                        AudioClip clip = footstepClips[stepIndex % footstepClips.Length];
                        stepIndex++;
                        if (clip != null && stepAudio != null)
                        {
                            stepAudio.pitch = Random.Range(0.94f, 1.06f);
                            stepAudio.PlayOneShot(clip, sprint ? 0.38f : 0.26f);
                        }
                    }
                }
            }
            else
            {
                stepTimer = 0.1f;
            }

            // Subtle sprint footstep dust & wading splash VFX
            if (inWater && horzMag > 0.6f)
            {
                waterRippleTimer -= Time.deltaTime;
                if (waterRippleTimer <= 0f)
                {
                    waterRippleTimer = 0.36f;
                    ProceduralVfxFactory.SpawnWaterSplash(new Vector3(transform.position.x, 0f, transform.position.z), 0.55f);
                }
            }
            else if (grounded && sprint && horzMag > walkSpeed * 1.1f)
            {
                sprintDustTimer -= Time.deltaTime;
                if (sprintDustTimer <= 0f)
                {
                    sprintDustTimer = 0.24f;
                    ProceduralVfxFactory.SpawnFootstepDust(transform.position, heavy: false);
                }
            }
        }

        private static Vector2 ReadMoveInput()
        {
            float x = 0f;
            float y = 0f;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) x -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) x += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) y -= 1f;
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) y += 1f;
                if (!Mathf.Approximately(x, 0f) || !Mathf.Approximately(y, 0f))
                {
                    return new Vector2(x, y);
                }
            }
#endif

            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;

            if (Mathf.Approximately(x, 0f) && Mathf.Approximately(y, 0f))
            {
                x = Input.GetAxisRaw("Horizontal");
                y = Input.GetAxisRaw("Vertical");
            }

            return new Vector2(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(y, -1f, 1f));
        }

        private static bool ReadSprint()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null &&
                (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed))
            {
                return true;
            }
#endif
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        }

        private static bool ReadJump()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                return true;
            }
#endif
            return Input.GetKeyDown(KeyCode.Space) || Input.GetButtonDown("Jump");
        }

        private static bool ReadCrouch()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null &&
                (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.cKey.isPressed))
            {
                return true;
            }
#endif
            return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        }

        private static bool ReadJumpHeld()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed)
            {
                return true;
            }
#endif
            return Input.GetKey(KeyCode.Space);
        }
    }
}
