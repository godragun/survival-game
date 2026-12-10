using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    public enum EquippedTool
    {
        Sword = 0,
        Pickaxe = 1
    }

    public enum SwordFightingStyle
    {
        Duelist = 0,   // Balanced 3-hit combo (Forehand / Backhand / Overhead)
        Berserker = 1, // Heavy sweeping multi-target cleaves (1.32x dmg)
        Viper = 2      // Fast piercing combo thrusts & extended reach
    }

    /// <summary>
    /// First-person Survival Sword & Miner's Pickaxe controller with tool switching ([X]/[4]/Scroll),
    /// 3 selectable Sword Fighting Styles ([Q] or [1/2/3]), glowing 3D slash arcs,
    /// [Left-Click] combos/mining, [Right-Click] Power Thrust, and [G] Throw/Recall.
    /// </summary>
    public class SurvivalSwordController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform swordPivot;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private GameObject swordVisualRoot;
        [SerializeField] private GameObject pickaxeVisualRoot;

        [Header("Swing & Drop")]
        [SerializeField] private float swingCooldown = 0.30f;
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
        private int swingMoveType; // 0 = forehand, 1 = backhand, 2 = overhead finisher, 3 = RMB power thrust
        private float comboResetTimer;
        private int nextComboStep;
        private float powerStrikeCooldown;
        private bool meleeHitResolved;
        private TrailRenderer bladeTrail;
        private WorldSwordPickup thrownSword;
        private float equipBlend = 1f;
        private bool equipTweening;
        private float throwWindup;
        private bool throwPending;
        private SwordFightingStyle currentStyle = SwordFightingStyle.Duelist;
        private EquippedTool activeTool = EquippedTool.Sword;
        private bool suppressedByRifle;
        private FirstPersonPlayerController cachedPlayer;
        private ObjectiveTracker cachedTracker;

        public void SetSuppressedByRifle(bool suppressed)
        {
            suppressedByRifle = suppressed;
            if (suppressed) swingActive = false;
            RefreshVisibility();
        }

        public bool HasSword => hasSword;
        public bool HasPickaxe { get; private set; }
        public EquippedTool ActiveTool => activeTool;
        public bool IsPickaxeEquipped => HasPickaxe && activeTool == EquippedTool.Pickaxe;
        public bool IsSwinging => swingActive;
        public float DamageMultiplier { get; private set; } = 1f;
        public SwordFightingStyle CurrentStyle => currentStyle;

        public void UnlockPickaxe()
        {
            HasPickaxe = true;
            EnsurePickaxeVisual();
            SwitchToTool(EquippedTool.Pickaxe, silent: true);
            ProceduralSfx.PlayAtPoint("upgrade", transform.position, 0.8f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + transform.forward * 0.7f, new Color(1f, 0.82f, 0.25f, 0.95f));
        }

        public void SwitchToTool(EquippedTool tool, bool silent = false)
        {
            if (tool == EquippedTool.Pickaxe && !HasPickaxe) return;
            if (tool == EquippedTool.Sword && !hasSword && thrownSword == null) return;

            activeTool = tool;
            if (tool == EquippedTool.Pickaxe)
            {
                EnsurePickaxeVisual();
            }

            nextComboStep = 0;
            swingActive = false;
            equipBlend = 0f;
            equipTweening = true;
            RefreshVisibility();

            if (!silent)
            {
                ProceduralSfx.PlayAtPoint("minigame_tick", transform.position, 0.6f);
                ProceduralVfxFactory.SpawnPickupSparkle(transform.position + transform.forward * 0.65f,
                    tool == EquippedTool.Pickaxe ? new Color(0.55f, 0.85f, 1f, 0.9f) : new Color(1f, 0.82f, 0.35f, 0.9f));
                if (cachedTracker == null) cachedTracker = FindAnyObjectByType<ObjectiveTracker>();
                cachedTracker?.ShowTransientMessage(
                    tool == EquippedTool.Pickaxe
                        ? "Switched to Miner's Pickaxe (2x Mining Power!) — [X / 4 / Scroll] Sword"
                        : "Switched to Survival Sword — [X / 4 / Scroll] Pickaxe", 2.0f);
            }
        }

        public string StyleDisplayLabel => IsPickaxeEquipped
            ? "TOOL: PICKAXE [X/4] (2x Mining)"
            : currentStyle switch
            {
                SwordFightingStyle.Berserker => "SWORD: BERSERKER [2] (Heavy Cleave)",
                SwordFightingStyle.Viper => "SWORD: VIPER [3] (Rapid Thrust)",
                _ => "SWORD: DUELIST [1] (3-Hit Combo)"
            };

        public void UpgradeBlade(float multiplier)
        {
            DamageMultiplier = Mathf.Max(DamageMultiplier, multiplier);
            ProceduralSfx.PlayAtPoint("anvil", transform.position, 0.75f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + transform.forward * 0.7f, new Color(1f, 0.78f, 0.28f, 0.95f));
            if (swordVisualRoot != null)
            {
                Renderer[] rs = swordVisualRoot.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rs.Length; i++)
                {
                    if (rs[i] != null && rs[i].material != null)
                    {
                        if (rs[i].material.HasProperty("_Metallic")) rs[i].material.SetFloat("_Metallic", 0.98f);
                        if (rs[i].material.HasProperty("_EmissionColor"))
                        {
                            rs[i].material.EnableKeyword("_EMISSION");
                            rs[i].material.SetColor("_EmissionColor", new Color(0.28f, 0.52f, 0.72f));
                        }
                    }
                }
            }
        }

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
            activeTool = EquippedTool.Sword;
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
            if (powerStrikeCooldown > 0f) powerStrikeCooldown -= Time.deltaTime;
            if (comboResetTimer > 0f)
            {
                comboResetTimer -= Time.deltaTime;
                if (comboResetTimer <= 0f) nextComboStep = 0;
            }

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

            if (suppressedByRifle) return;

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                HandleStyleSwitchInput();

                if (ReadThrowPressed())
                {
                    if (activeTool == EquippedTool.Sword && hasSword)
                    {
                        ThrowSword();
                        return;
                    }

                    if (!hasSword && thrownSword != null)
                    {
                        RecallSword();
                        return;
                    }
                }

                bool canUseHeldTool = IsPickaxeEquipped || (activeTool == EquippedTool.Sword && hasSword);
                if (canUseHeldTool && !IsPickaxeEquipped && ReadPowerStrikePressed() && cooldownTimer <= 0f && powerStrikeCooldown <= 0f)
                {
                    TriggerPowerStrike();
                }
                else if (canUseHeldTool && ReadSwingPressed() && cooldownTimer <= 0f)
                {
                    TriggerSwing();
                }
            }

            if (IsPickaxeEquipped || (activeTool == EquippedTool.Sword && hasSword))
            {
                AnimateSword();
            }
        }

        private void HandleStyleSwitchInput()
        {
            if (HasPickaxe)
            {
                bool togglePickSword = false;
                bool selectPickaxe = false;
                bool scrollSwitch = false;
#if ENABLE_INPUT_SYSTEM
                if (Keyboard.current != null)
                {
                    if (Keyboard.current.xKey.wasPressedThisFrame) togglePickSword = true;
                    if (Keyboard.current.digit4Key.wasPressedThisFrame) selectPickaxe = true;
                }
                if (Mouse.current != null && Mathf.Abs(Mouse.current.scroll.ReadValue().y) > 0.05f)
                {
                    scrollSwitch = true;
                }
#endif
                if (Input.GetKeyDown(KeyCode.X)) togglePickSword = true;
                if (Input.GetKeyDown(KeyCode.Alpha4)) selectPickaxe = true;
                if (Mathf.Abs(Input.mouseScrollDelta.y) > 0.05f) scrollSwitch = true;

                if (selectPickaxe)
                {
                    if (activeTool != EquippedTool.Pickaxe) SwitchToTool(EquippedTool.Pickaxe);
                    return;
                }
                if (togglePickSword || scrollSwitch)
                {
                    EquippedTool next = activeTool == EquippedTool.Pickaxe ? EquippedTool.Sword : EquippedTool.Pickaxe;
                    if (next == EquippedTool.Sword && !hasSword && thrownSword == null) next = EquippedTool.Pickaxe;
                    if (next != activeTool) SwitchToTool(next);
                    return;
                }
            }

            SwordFightingStyle? target = null;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.qKey.wasPressedThisFrame) target = (SwordFightingStyle)(((int)currentStyle + 1) % 3);
                else if (Keyboard.current.digit1Key.wasPressedThisFrame) target = SwordFightingStyle.Duelist;
                else if (Keyboard.current.digit2Key.wasPressedThisFrame) target = SwordFightingStyle.Berserker;
                else if (Keyboard.current.digit3Key.wasPressedThisFrame) target = SwordFightingStyle.Viper;
            }
#endif
            if (!target.HasValue)
            {
                if (Input.GetKeyDown(KeyCode.Q)) target = (SwordFightingStyle)(((int)currentStyle + 1) % 3);
                else if (Input.GetKeyDown(KeyCode.Alpha1)) target = SwordFightingStyle.Duelist;
                else if (Input.GetKeyDown(KeyCode.Alpha2)) target = SwordFightingStyle.Berserker;
                else if (Input.GetKeyDown(KeyCode.Alpha3)) target = SwordFightingStyle.Viper;
            }

            if (target.HasValue)
            {
                if (activeTool != EquippedTool.Sword && hasSword)
                {
                    activeTool = EquippedTool.Sword;
                    RefreshVisibility();
                    equipBlend = 0f;
                    equipTweening = true;
                }

                if (target.Value != currentStyle)
                {
                    currentStyle = target.Value;
                    nextComboStep = 0;
                    ProceduralSfx.PlayAtPoint("minigame_tick", transform.position, 0.55f);
                    if (cachedTracker == null) cachedTracker = FindAnyObjectByType<ObjectiveTracker>();
                    cachedTracker?.ShowTransientMessage($"Combat Stance: {StyleDisplayLabel}", 2.0f);
                }
            }
        }

        public void TriggerSwing()
        {
            bool usingPickaxe = IsPickaxeEquipped;
            if (!usingPickaxe && !hasSword) return;

            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonPlayerController>();
            if (cachedPlayer != null && !cachedPlayer.TryConsumeStamina(usingPickaxe ? 0.03f : 0.045f))
            {
                if (cachedTracker == null) cachedTracker = FindAnyObjectByType<ObjectiveTracker>();
                cachedTracker?.ShowTransientMessage("Low Stamina (MP)! Catch your breath...", 1.2f);
                return;
            }

            if (usingPickaxe)
            {
                swingMoveType = 2; // Crisp mining overhead chop
                swingDuration = 0.23f;
                cooldownTimer = 0.27f;
            }
            else
            {
                swingMoveType = nextComboStep;
                nextComboStep = (nextComboStep + 1) % 3;
                comboResetTimer = 1.05f;

                bool isFinisher = swingMoveType == 2;
                if (currentStyle == SwordFightingStyle.Berserker)
                {
                    swingDuration = isFinisher ? 0.36f : 0.30f;
                    cooldownTimer = isFinisher ? 0.44f : 0.36f;
                }
                else if (currentStyle == SwordFightingStyle.Viper)
                {
                    swingDuration = isFinisher ? 0.22f : 0.17f;
                    cooldownTimer = isFinisher ? 0.25f : 0.18f;
                }
                else
                {
                    swingDuration = isFinisher ? 0.30f : 0.23f;
                    cooldownTimer = isFinisher ? 0.38f : 0.28f;
                }
            }

            swingTimer = swingDuration;
            swingActive = true;
            meleeHitResolved = false;
            if (!usingPickaxe && bladeTrail != null) bladeTrail.emitting = true;

            if (!usingPickaxe)
            {
                bool isFin = swingMoveType == 2;
                SpawnVisibleSlashVfx(isFin, isPowerThrust: false);
                ProceduralSfx.PlayAtPoint("sword_swing", transform.position, isFin ? 0.72f : 0.52f);
                VoiceAndEffortAudio.PlayEffortGrunt(transform.position, isFin ? 0.65f : 0.46f);
            }
            else
            {
                ProceduralSfx.PlayAtPoint("sword_swing", transform.position, 0.46f);
            }
        }

        public void TriggerPowerStrike()
        {
            if (!hasSword) return;
            FirstPersonPlayerController pc = FindAnyObjectByType<FirstPersonPlayerController>();
            if (pc != null && !pc.TryConsumeStamina(0.20f))
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Low Stamina for Power Thrust!", 1.4f);
                return;
            }

            swingMoveType = 3;
            nextComboStep = 0;
            powerStrikeCooldown = 1.15f;
            swingDuration = 0.30f;
            cooldownTimer = 0.34f;
            swingTimer = swingDuration;
            swingActive = true;
            meleeHitResolved = false;
            if (bladeTrail != null) bladeTrail.emitting = true;

            pc?.AddForwardImpulse(0.85f);
            SpawnVisibleSlashVfx(isFinisher: true, isPowerThrust: true);
            ProceduralSfx.PlayAtPoint("sword_swing", transform.position, 0.80f);
            VoiceAndEffortAudio.PlayEffortGrunt(transform.position, 0.75f, 0.86f, 0.98f);
        }

        private void SpawnVisibleSlashVfx(bool isFinisher, bool isPowerThrust)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            bool viperThrust = currentStyle == SwordFightingStyle.Viper || isPowerThrust;
            float roll = swingMoveType switch
            {
                1 => -155f,                                         // Backhand opposite sweep
                2 => isPowerThrust ? 0f : -88f,                     // Overhead cleave
                _ => currentStyle == SwordFightingStyle.Berserker ? 18f : 26f // Forehand diagonal sweep
            };

            Color cA = currentStyle switch
            {
                SwordFightingStyle.Berserker => new Color(1f, 0.52f, 0.14f, 1f),
                SwordFightingStyle.Viper => new Color(0.24f, 1f, 0.82f, 1f),
                _ => isFinisher ? new Color(1f, 0.88f, 0.32f, 1f) : new Color(0.62f, 0.92f, 1f, 1f)
            };
            Color cB = currentStyle == SwordFightingStyle.Berserker
                ? new Color(1f, 0.18f, 0.08f, 0.9f)
                : new Color(0.95f, 0.98f, 1f, 0.9f);

            float arcRadius = currentStyle == SwordFightingStyle.Berserker ? 1.38f : 1.12f;
            float arcSpan = currentStyle == SwordFightingStyle.Berserker ? 136f : 112f;

            ProceduralVfxFactory.SpawnSlashArc(
                cam.transform.position,
                cam.transform.forward,
                cam.transform.right,
                cam.transform.up,
                roll,
                cA,
                cB,
                radius: arcRadius,
                arcDegrees: arcSpan,
                isThrust: isPowerThrust || (currentStyle == SwordFightingStyle.Viper && !isFinisher));
        }

        private void PerformMeleeHitCheck()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 origin = cam.transform.position;
            Vector3 forward = cam.transform.forward;
            bool isPower = swingMoveType == 3;
            bool isFinisher = swingMoveType == 2 || isPower;
            float styleDmgMul = IsPickaxeEquipped ? 0.65f : currentStyle switch
            {
                SwordFightingStyle.Berserker => 1.32f,
                SwordFightingStyle.Viper => 0.88f,
                _ => 1.0f
            };
            float dmg = (IsPickaxeEquipped ? swordDamage : (swingMoveType switch
            {
                1 => swordDamage * 1.2f,  // Backhand
                2 => swordDamage * 1.75f, // Overhead Finisher
                3 => swordDamage * 1.50f, // Power Thrust (AoE cone)
                _ => swordDamage          // Forehand
            })) * DamageMultiplier * styleDmgMul;
            float styleReachBonus = (!IsPickaxeEquipped && currentStyle == SwordFightingStyle.Viper)
                ? 0.95f
                : ((!IsPickaxeEquipped && currentStyle == SwordFightingStyle.Berserker) ? 0.40f : 0f);
            float reach = (isPower ? meleeHitRange + 0.75f : (swingMoveType == 2 ? meleeHitRange + 0.25f : meleeHitRange)) + styleReachBonus;

            if (IsPickaxeEquipped && Physics.Raycast(origin, forward, out RaycastHit directOreHit, reach + 1.5f, ~0, QueryTriggerInteraction.Collide))
            {
                IronOreNode directOre = directOreHit.collider.GetComponentInParent<IronOreNode>();
                if (directOre != null && interactor != null && directOre.CanInteract(interactor))
                {
                    directOre.Interact(interactor);
                    return;
                }
            }

            var hitZombies = new System.Collections.Generic.List<ZombieEnemy>();
            Collider[] nearCols = Physics.OverlapSphere(origin + forward * 1.15f, (isPower || currentStyle == SwordFightingStyle.Berserker) ? 1.55f : 1.05f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nearCols.Length; i++)
            {
                ZombieEnemy z = nearCols[i].GetComponentInParent<ZombieEnemy>();
                if (z != null && !z.IsDead && !hitZombies.Contains(z))
                {
                    hitZombies.Add(z);
                }
            }

            RaycastHit[] hits = Physics.SphereCastAll(origin, (isPower || currentStyle == SwordFightingStyle.Berserker) ? 0.92f : 0.58f, forward, reach, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                ZombieEnemy z = hits[i].collider.GetComponentInParent<ZombieEnemy>();
                if (z != null && !z.IsDead && !hitZombies.Contains(z))
                {
                    hitZombies.Add(z);
                }
            }

            if (hitZombies.Count > 0)
            {
                hitZombies.Sort((a, b) =>
                    (a.transform.position - origin).sqrMagnitude.CompareTo((b.transform.position - origin).sqrMagnitude));

                int maxTargets = (isPower || currentStyle == SwordFightingStyle.Berserker) ? Mathf.Min(3, hitZombies.Count) : 1;
                bool anyKilled = false;
                for (int i = 0; i < maxTargets; i++)
                {
                    hitZombies[i].TakeHit(dmg, origin, isHeavyFinisher: isFinisher);
                    if (hitZombies[i].IsDead) anyKilled = true;
                }

                if (isPower)
                {
                    ProceduralVfxFactory.SpawnShockwaveRing(
                        "VFX_PowerStrike",
                        origin + forward * 1.8f,
                        new Color(1f, 0.90f, 0.55f, 0.95f),
                        new Color(0.55f, 0.85f, 1f, 0.8f),
                        speed: 3.6f, size: 0.22f);
                }

                FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: anyKilled || isFinisher);
                FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(
                    anyKilled || isFinisher ? -2.3f : -1.35f,
                    Random.Range(-1.0f, 1.0f),
                    anyKilled ? 1.6f : 0.8f);
                GameStateManager.Instance?.TriggerHitstop(anyKilled || isFinisher ? 0.044f : 0.028f);
                return;
            }

            // Huntable wildlife & Dragon hit detection
            var hitAnimals = new System.Collections.Generic.List<WildAnimalAI>();
            DragonController hitDragon = null;
            for (int i = 0; i < nearCols.Length; i++)
            {
                WildAnimalAI animal = nearCols[i].GetComponentInParent<WildAnimalAI>();
                if (animal != null && !animal.IsDead && !animal.IsTamed && !hitAnimals.Contains(animal)) hitAnimals.Add(animal);
                if (hitDragon == null) hitDragon = nearCols[i].GetComponentInParent<DragonController>();
            }
            for (int i = 0; i < hits.Length; i++)
            {
                WildAnimalAI animal = hits[i].collider.GetComponentInParent<WildAnimalAI>();
                if (animal != null && !animal.IsDead && !animal.IsTamed && !hitAnimals.Contains(animal)) hitAnimals.Add(animal);
                if (hitDragon == null) hitDragon = hits[i].collider.GetComponentInParent<DragonController>();
            }
            if (hitDragon != null && !hitDragon.IsDefeated)
            {
                float dragonDmg = IsPickaxeEquipped ? 15f : (isFinisher ? 32f : 25f);
                hitDragon.TakeMeleeDamage(dragonDmg, origin, IsPickaxeEquipped);
                FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: hitDragon.IsDefeated);
                FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-1.4f, Random.Range(-0.7f, 0.7f), 0.7f);
                return;
            }
            if (DungeonLevelManager.Instance != null && DungeonLevelManager.Instance.IsPlayerInsideDungeon)
            {
                FindAnyObjectByType<DragonAwarenessSystem>()?.ReportNoise(origin, 0.24f);
            }
            if (hitAnimals.Count > 0)
            {
                hitAnimals.Sort((a, b) => (a.transform.position - origin).sqrMagnitude.CompareTo((b.transform.position - origin).sqrMagnitude));
                hitAnimals[0].TakeHit(dmg, origin);
                FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: hitAnimals[0].IsDead);
                FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-1.35f, Random.Range(-0.8f, 0.8f), 0.7f);
                GameStateManager.Instance?.TriggerHitstop(hitAnimals[0].IsDead ? 0.042f : 0.025f);
                return;
            }

            // Mineable Iron Ore veins, Mango Trees & destructible props
            float mineReach = reach + 1.4f;
            if (Physics.Raycast(origin, forward, out RaycastHit envHit, mineReach, ~0, QueryTriggerInteraction.Collide))
            {
                IronOreNode ore = envHit.collider.GetComponentInParent<IronOreNode>();
                if (ore != null && interactor != null && ore.CanInteract(interactor))
                {
                    ore.Interact(interactor);
                    return;
                }

                MangoTreeInteractable mangoTree = envHit.collider.GetComponentInParent<MangoTreeInteractable>();
                if (mangoTree != null && interactor != null && mangoTree.CanInteract(interactor))
                {
                    mangoTree.Interact(interactor);
                    return;
                }

                WoodenCrateInteractable crate = envHit.collider.GetComponentInParent<WoodenCrateInteractable>();
                if (crate != null && interactor != null && crate.CanInteract(interactor))
                {
                    crate.TakeWeaponDamage(IsPickaxeEquipped || isPower ? 2 : 1, interactor);
                    return;
                }

                AncientTreasureChest chest = envHit.collider.GetComponentInParent<AncientTreasureChest>();
                if (chest != null && interactor != null && chest.CanInteract(interactor))
                {
                    chest.ApplyChestDamage(IsPickaxeEquipped || isPower ? 2 : 1, interactor);
                    return;
                }

                if (isPower)
                {
                    ChoppableTree tree = envHit.collider.GetComponentInParent<ChoppableTree>();
                    if (tree != null && interactor != null && tree.CanInteract(interactor))
                    {
                        tree.Interact(interactor);
                        if (!tree.IsChopped && tree.CanInteract(interactor)) tree.Interact(interactor);
                    }
                }
            }
            else
            {
                for (int i = 0; i < hits.Length; i++)
                {
                    IronOreNode ore = hits[i].collider.GetComponentInParent<IronOreNode>();
                    if (ore != null && interactor != null && ore.CanInteract(interactor))
                    {
                        ore.Interact(interactor);
                        return;
                    }
                }
            }
        }

        private void EnsurePickaxeVisual()
        {
            if (pickaxeVisualRoot != null || swordPivot == null) return;
            Transform existing = swordPivot.Find("MinerPickaxeModel");
            if (existing != null)
            {
                pickaxeVisualRoot = existing.gameObject;
                return;
            }
            pickaxeVisualRoot = SwordMeshFactory.BuildPickaxeVisualHierarchy(swordPivot, "MinerPickaxeModel");
            if (pickaxeVisualRoot != null)
            {
                pickaxeVisualRoot.transform.localPosition = new Vector3(0.02f, -0.05f, 0.04f);
                pickaxeVisualRoot.transform.localRotation = Quaternion.Euler(8f, -10f, 0f);
            }
        }

        private void RefreshVisibility()
        {
            if (HasPickaxe && pickaxeVisualRoot == null && swordPivot != null)
            {
                EnsurePickaxeVisual();
            }

            bool showSword = !suppressedByRifle && hasSword && activeTool == EquippedTool.Sword;
            bool showPickaxe = !suppressedByRifle && HasPickaxe && activeTool == EquippedTool.Pickaxe;

            if (swordVisualRoot != null)
            {
                swordVisualRoot.SetActive(showSword);
            }
            if (pickaxeVisualRoot != null)
            {
                pickaxeVisualRoot.SetActive(showPickaxe);
            }
            if (bladeTrail != null && !showSword)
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

                // 4 distinct combat swing arcs so slashes & power thrusts look awesome
                if (swingMoveType == 1)
                {
                    // Reverse backhand cross-slash (left -> right)
                    swordPivot.localPosition = baseLocalPos + new Vector3(0.24f * arc, -0.06f * arc, 0.20f * arc);
                    swordPivot.localRotation = baseLocalRot * Quaternion.Euler(52f * arc, 48f * arc, -46f * arc);
                }
                else if (swingMoveType == 2)
                {
                    // Overhead heavy finisher cleave
                    float chop = Mathf.Sin(t * Mathf.PI);
                    swordPivot.localPosition = baseLocalPos + new Vector3(-0.08f * chop, 0.14f * (1f - t) - 0.18f * t, 0.28f * chop);
                    swordPivot.localRotation = baseLocalRot * Quaternion.Euler(96f * t - 26f, -12f * chop, 18f * chop);
                }
                else if (swingMoveType == 3)
                {
                    // Forward piercing Power Thrust lunge
                    swordPivot.localPosition = baseLocalPos + new Vector3(-0.10f * arc, 0.02f * arc, 0.44f * arc);
                    swordPivot.localRotation = baseLocalRot * Quaternion.Euler(74f * arc, -14f * arc, 78f * arc);
                }
                else
                {
                    // Forehand slash (right -> left)
                    swordPivot.localPosition = baseLocalPos + new Vector3(-0.20f * arc, -0.08f * arc, 0.22f * arc);
                    swordPivot.localRotation = baseLocalRot * Quaternion.Euler(64f * arc, -48f * arc, 38f * arc);
                }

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

        private static bool ReadPowerStrikePressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) return true;
#endif
            return Input.GetMouseButtonDown(1);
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
