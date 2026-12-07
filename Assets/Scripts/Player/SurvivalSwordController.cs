using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// First-person Survival Sword controller: realistic 3D sword viewmodel, Left-Click slash,
    /// [G] to throw the sword into the world, and [E] to pick it back up.
    /// </summary>
    public class SurvivalSwordController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform swordPivot;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private GameObject swordVisualRoot;

        [Header("Swing & Throw")]
        [SerializeField] private float swingCooldown = 0.34f;
        [SerializeField] private float swingDuration = 0.24f;
        [SerializeField] private float throwSpeed = 16f;
        [SerializeField] private float swordDamage = 35f;
        [SerializeField] private float meleeHitRange = 3.0f;
        [SerializeField] private bool hasSword = true;

        private Vector3 baseLocalPos;
        private Quaternion baseLocalRot;
        private float cooldownTimer;
        private float swingTimer;
        private bool swingActive;
        private TrailRenderer bladeTrail;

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
            RefreshVisibility();
        }

        public void ThrowSword()
        {
            if (!hasSword) return;

            hasSword = false;
            swingActive = false;
            RefreshVisibility();

            Camera cam = Camera.main;
            Vector3 origin = cam != null ? cam.transform.position + cam.transform.forward * 0.85f - cam.transform.up * 0.1f : transform.position + transform.forward;
            Vector3 forward = cam != null ? cam.transform.forward : transform.forward;

            GameObject worldSword = new GameObject("Thrown_SurvivalSword");
            worldSword.transform.position = origin;
            worldSword.transform.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(75f, 0f, 0f);

            SwordMeshFactory.BuildSwordVisualHierarchy(worldSword.transform, "SwordVisual");

            BoxCollider col = worldSword.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.22f, 0f);
            col.size = new Vector3(0.18f, 0.92f, 0.22f);

            Rigidbody rb = worldSword.AddComponent<Rigidbody>();
            rb.mass = 1.2f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = forward * throwSpeed + Vector3.up * 2.4f;
            rb.angularVelocity = worldSword.transform.right * 14f;

            WorldSwordPickup pickup = worldSword.AddComponent<WorldSwordPickup>();
            pickup.Initialize(interactor, enableThrowImpact: true);

            ProceduralSfx.PlayAtPoint("sword_swing", origin, 0.65f);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Threw Survival Sword! Walk up and press [E] to pick it up.", 2.6f);
        }

        private void Update()
        {
            if (swordPivot == null) return;

            bool allowGameplay = GameStateManager.Instance == null || GameStateManager.Instance.IsGameplayInputAllowed;
            if (!allowGameplay) return;

            if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

            if (hasSword && Cursor.lockState == CursorLockMode.Locked)
            {
                if (ReadThrowPressed())
                {
                    ThrowSword();
                    return;
                }

                if (ReadSwingPressed() && cooldownTimer <= 0f)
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
            if (bladeTrail != null) bladeTrail.emitting = true;
            ProceduralSfx.PlayAtPoint("sword_swing", transform.position, 0.45f);
            PerformMeleeHitCheck();
        }

        private void PerformMeleeHitCheck()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 origin = cam.transform.position;
            Vector3 forward = cam.transform.forward;

            ZombieEnemy bestTarget = null;
            float bestDistSq = float.MaxValue;

            // Point-blank overlap check so zombies right in front of the player always register hits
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

            // Extended forward sweep past props/terrain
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
            if (swingActive)
            {
                swingTimer -= Time.deltaTime;
                float t = 1f - Mathf.Clamp01(swingTimer / Mathf.Max(0.01f, swingDuration));
                float arc = Mathf.Sin(t * Mathf.PI);

                swordPivot.localPosition = baseLocalPos + new Vector3(-0.20f * arc, -0.08f * arc, 0.22f * arc);
                swordPivot.localRotation = baseLocalRot * Quaternion.Euler(64f * arc, -48f * arc, 38f * arc);

                if (swingTimer <= 0f)
                {
                    swingActive = false;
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
