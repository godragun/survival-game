using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// First-person Survival Sword controller: realistic 3D sword viewmodel, Left-Click slash,
    /// [G] to drop / recall the sword, and [E] to pick it back up.
    /// </summary>
    public class SurvivalSwordController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform swordPivot;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private GameObject swordVisualRoot;

        [Header("Swing & Drop")]
        [SerializeField] private float swingCooldown = 0.34f;
        [SerializeField] private float swingDuration = 0.24f;
        [SerializeField] private float swordDamage = 35f;
        [SerializeField] private float meleeHitRange = 3.0f;
        [SerializeField] private bool hasSword = true;
        [SerializeField] private float recallMaxRange = 28f;

        private Vector3 baseLocalPos;
        private Quaternion baseLocalRot;
        private float cooldownTimer;
        private float swingTimer;
        private bool swingActive;
        private bool meleeHitResolved;
        private TrailRenderer bladeTrail;
        private WorldSwordPickup thrownSword;
        private float equipBlend = 1f;
        private bool equipTweening;
        private float throwWindup;
        private bool throwPending;

        public bool HasSword => hasSword;
        public bool IsSwinging => swingActive;

        private void Awake()
        {
            if (interactor == null)
            {
                interactor = GetComponentInParent<PlayerInteractor>();
            }

            if (swordPivot != null)
            {
                baseLocalPos = swordPivot.localPosition;
                baseLocalRot = swordPivot.localRotation;
                if (swordVisualRoot == null && swordPivot.childCount > 0)
                {
                    swordVisualRoot = swordPivot.GetChild(0).gameObject;
                }
            }

            RefreshVisibility();
            if (swordVisualRoot != null)
            {
                bladeTrail = ProceduralVfxFactory.AttachBladeTrail(swordVisualRoot.transform, new Vector3(0f, 0.64f, 0f));
            }
        }

        public void Bind(Transform pivot, GameObject visualRoot, PlayerInteractor ownerInteractor, bool startEquipped = true)
        {
            swordPivot = pivot;
            swordVisualRoot = visualRoot;
            interactor = ownerInteractor;
            hasSword = startEquipped;
            if (swordPivot != null)
            {
                baseLocalPos = swordPivot.localPosition;
                baseLocalRot = swordPivot.localRotation;
            }

            if (swordVisualRoot != null)
            {
                bladeTrail = ProceduralVfxFactory.AttachBladeTrail(swordVisualRoot.transform, new Vector3(0f, 0.64f, 0f));
            }

            RefreshVisibility();
        }

        public void EquipSword()
        {
            hasSword = true;
            thrownSword = null;
            equipBlend = 0f;
            equipTweening = true;
            RefreshVisibility();
            if (swordPivot != null)
            {
                swordPivot.localPosition = baseLocalPos + new Vector3(0.25f, -0.35f, -0.2f);
                swordPivot.localRotation = baseLocalRot * Quaternion.Euler(55f, -20f, 10f);
            }
        }

        public void RegisterThrownSword(WorldSwordPickup pickup)
        {
            thrownSword = pickup;
        }

        public void ClearThrownSword(WorldSwordPickup pickup)
        {
            if (thrownSword == pickup)
            {
                thrownSword = null;
            }
        }

        public void ThrowSword()
        {
            if (!hasSword || throwPending) return;

            throwPending = true;
            throwWindup = 0.12f;
            swingActive = false;
            if (bladeTrail != null) bladeTrail.emitting = false;
        }

        private void CompleteThrow()
        {
            throwPending = false;
            hasSword = false;
            swingActive = false;
            RefreshVisibility();

            // Soft drop at the player's feet — no launch bounce across the map
            Transform body = transform.root != null ? transform.root : transform;
            Vector3 forward = body.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();

            Vector3 origin = body.position + forward * 0.65f + Vector3.up * 0.95f;

            GameObject worldSword = new GameObject("Dropped_SurvivalSword");
            worldSword.transform.position = origin;
            worldSword.transform.rotation = Quaternion.Euler(12f, body.eulerAngles.y, 78f);

            SwordMeshFactory.BuildSwordVisualHierarchy(worldSword.transform, "SwordVisual");

            BoxCollider col = worldSword.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.22f, 0f);
            col.size = new Vector3(0.18f, 0.92f, 0.22f);

            PhysicsMaterial noBounce = new PhysicsMaterial("SwordDropNoBounce")
            {
                bounciness = 0f,
                dynamicFriction = 0.95f,
                staticFriction = 0.95f,
                bounceCombine = PhysicsMaterialCombine.Minimum,
                frictionCombine = PhysicsMaterialCombine.Maximum
            };
            col.material = noBounce;

            Rigidbody rb = worldSword.AddComponent<Rigidbody>();
            rb.mass = 2.4f;
            rb.linearDamping = 4.5f;
            rb.angularDamping = 6.5f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.linearVelocity = Vector3.down * 1.2f + forward * 0.35f;
            rb.angularVelocity = Vector3.zero;
            rb.maxAngularVelocity = 4f;

            WorldSwordPickup pickup = worldSword.AddComponent<WorldSwordPickup>();
            pickup.Initialize(interactor, enableThrowImpact: false);
            thrownSword = pickup;
            pickup.BindOwnerSword(this);

            ProceduralSfx.PlayAtPoint("pickup", origin, 0.4f);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Sword dropped. [G] Recall  |  [E] Pick up", 2.2f);
        }

        public void RecallSword()
        {
            if (hasSword || thrownSword == null) return;

            Vector3 from = thrownSword.transform.position;
            float dist = Vector3.Distance(from, transform.position);
            if (dist > recallMaxRange)
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Sword too far to recall — walk closer or press [E].", 2.2f);
                return;
            }

            WorldSwordPickup pickup = thrownSword;
            thrownSword = null;
            if (pickup != null)
            {
                ProceduralVfxFactory.SpawnSwordImpactBurst(from);
                Destroy(pickup.gameObject);
            }

            EquipSword();
            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.75f);
            FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-0.45f, 0f, 0.2f);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Sword recalled!", 1.6f);
        }

        private void Update()
        {
            if (swordPivot == null) return;

            bool allowGameplay = GameStateManager.Instance == null || GameStateManager.Instance.IsGameplayInputAllowed;
            if (!allowGameplay) return;

            if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

            if (throwPending)
            {
                throwWindup -= Time.deltaTime;
                float t = 1f - Mathf.Clamp01(throwWindup / 0.12f);
                swordPivot.localPosition = baseLocalPos + new Vector3(-0.12f * t, 0.08f * t, -0.18f * t);
                swordPivot.localRotation = baseLocalRot * Quaternion.Euler(-28f * t, 18f * t, -12f * t);
                if (throwWindup <= 0f)
                {
                    CompleteThrow();
                }

                return;
            }

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                if (ReadThrowPressed())
                {
                    if (hasSword)
                    {
                        ThrowSword();
                        return;
                    }

                    if (thrownSword != null)
                    {
                        RecallSword();
                        return;
                    }
                }

                if (hasSword && ReadSwingPressed() && cooldownTimer <= 0f)
                {
                    TriggerSwing();
                }
            }

            if (hasSword)
            {
                AnimateSword();
            }
        }

        public void TriggerSwing()
        {
            if (!hasSword) return;
            cooldownTimer = swingCooldown;
            swingTimer = swingDuration;
            swingActive = true;
            meleeHitResolved = false;
            if (bladeTrail != null) bladeTrail.emitting = true;
            ProceduralSfx.PlayAtPoint("sword_swing", transform.position, 0.45f);
        }

        private void PerformMeleeHitCheck()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 origin = cam.transform.position;
            Vector3 forward = cam.transform.forward;

            ZombieEnemy bestTarget = null;
            float bestDistSq = float.MaxValue;

            Collider[] nearCols = Physics.OverlapSphere(origin + forward * 1.1f, 1.05f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nearCols.Length; i++)
            {
                ZombieEnemy z = nearCols[i].GetComponentInParent<ZombieEnemy>();
                if (z == null || z.IsDead) continue;
                float dSq = (z.transform.position - origin).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestTarget = z;
                }
            }

            if (bestTarget == null)
            {
                RaycastHit[] hits = Physics.SphereCastAll(origin, 0.58f, forward, meleeHitRange, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hits.Length; i++)
                {
                    ZombieEnemy z = hits[i].collider.GetComponentInParent<ZombieEnemy>();
                    if (z == null || z.IsDead) continue;
                    float dSq = (z.transform.position - origin).sqrMagnitude;
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        bestTarget = z;
                    }
                }
            }

            if (bestTarget != null)
            {
                bestTarget.TakeHit(swordDamage, origin);
                bool killed = bestTarget.IsDead;
                FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: killed);
                FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(
                    killed ? -2.1f : -1.35f,
                    Random.Range(-0.9f, 0.9f),
                    killed ? 1.5f : 0.8f);
                GameStateManager.Instance?.TriggerHitstop(killed ? 0.042f : 0.030f);
            }
        }

        private void RefreshVisibility()
        {
            if (swordVisualRoot != null)
            {
                swordVisualRoot.SetActive(hasSword);
            }
            if (bladeTrail != null && !hasSword)
            {
                bladeTrail.emitting = false;
            }
        }

        private void AnimateSword()
        {
            if (equipTweening)
            {
                equipBlend = Mathf.MoveTowards(equipBlend, 1f, Time.deltaTime * 7.5f);
                float e = Mathf.SmoothStep(0f, 1f, equipBlend);
                swordPivot.localPosition = Vector3.Lerp(
                    baseLocalPos + new Vector3(0.25f, -0.35f, -0.2f),
                    baseLocalPos,
                    e);
                swordPivot.localRotation = Quaternion.Slerp(
                    baseLocalRot * Quaternion.Euler(55f, -20f, 10f),
                    baseLocalRot,
                    e);
                if (equipBlend >= 0.999f)
                {
                    equipTweening = false;
                }

                return;
            }

            if (swingActive)
            {
                swingTimer -= Time.deltaTime;
                float t = 1f - Mathf.Clamp01(swingTimer / Mathf.Max(0.01f, swingDuration));
                float arc = Mathf.Sin(t * Mathf.PI);

                // Resolve hit near mid-arc for satisfying timing
                if (!meleeHitResolved && t >= 0.38f)
                {
                    meleeHitResolved = true;
                    PerformMeleeHitCheck();
                }

                swordPivot.localPosition = baseLocalPos + new Vector3(-0.20f * arc, -0.08f * arc, 0.22f * arc);
                swordPivot.localRotation = baseLocalRot * Quaternion.Euler(64f * arc, -48f * arc, 38f * arc);

                if (swingTimer <= 0f)
                {
                    swingActive = false;
                    if (!meleeHitResolved)
                    {
                        PerformMeleeHitCheck();
                    }

                    if (bladeTrail != null) bladeTrail.emitting = false;
                }

                return;
            }

            float bob = Mathf.Sin(Time.time * 2.2f) * 0.012f;
            float sway = Mathf.Cos(Time.time * 1.4f) * 0.008f;
            swordPivot.localPosition = baseLocalPos + new Vector3(sway, bob, 0f);
            swordPivot.localRotation = baseLocalRot;
        }

        private static bool ReadSwingPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
#endif
            return Input.GetMouseButtonDown(0);
        }

        private static bool ReadThrowPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame) return true;
#endif
            return Input.GetKeyDown(KeyCode.G);
        }
    }
}
