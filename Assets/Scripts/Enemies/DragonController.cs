using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Gamora.LastSignal
{
    public enum DragonSpeciesType
    {
        Usurper = 0,
        TerrorBringer = 1,
        SoulEater = 2,
        Nightmare = 3
    }

    /// <summary>
    /// 3-Phase Boss Dragon powered by "Dragon for Boss Monster HP" (FourEvilDragonsHP):
    /// Supports all 4 species (Usurper, TerrorBringer, SoulEater, Nightmare) with real Animator states,
    /// URP material conversion, Fireball/Flame VFX, strict Gun-only damage immunity, and Boss HUD.
    /// </summary>
    [RequireComponent(typeof(DragonAwarenessSystem))]
    public class DragonController : MonoBehaviour
    {
        [Header("Dragon Identity")]
        [SerializeField] private DragonSpeciesType species = DragonSpeciesType.Usurper;
        [SerializeField] private string bossDisplayName = "THE ANCIENT DRAGON";
        [SerializeField] private bool isMainVaultBoss = true;
        [SerializeField] private float targetHeight = 4.6f;
        [SerializeField] private GameObject dragonModelPrefab;

        [Header("Combat Stats")]
        [SerializeField] private float maxHealth = 600f;
        [SerializeField] private float fireBreathCooldown = 4.0f;
        [SerializeField] private float fireBreathRange = 20f;

        private float currentHealth;
        private DragonAwarenessSystem awareness;
        private Transform visualRig;
        private Animator dragonAnim;
        private Transform headBone;
        private Light eyeLightL;
        private Light eyeLightR;

        private DragonState prevState = DragonState.Sleeping;
        private int bossPhase = 1;
        private Vector3 cavernAnchor;
        private bool anchorInitialized;
        private Vector3 patrolOffset;
        private float nextPatrolPickTime;
        private float breathTimer;
        private float wingBuffetCooldown;
        private float breathWindupTimer;
        private bool chargingFireBreath;
        private float staggerTimer;
        private float damageAccumForStagger;
        private float smokeVfxTimer;
        private float roarCooldown;
        private string currentAnimState = string.Empty;
        private bool deathPoseFrozen;
        private float deadSinceTime;

        private FirstPersonPlayerController cachedPlayer;
        private GameHUD cachedHud;
        private ObjectiveTracker cachedTracker;
        private float nextPlayerFindTime;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public int BossPhase => bossPhase;
        public bool IsMainVaultBoss => isMainVaultBoss;
        public bool IsDefeated => awareness != null && awareness.State == DragonState.Defeated;

        public static DragonController FindMainVaultBoss()
        {
            DragonController[] all = FindObjectsByType<DragonController>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].isMainVaultBoss) return all[i];
            }
            return all.Length > 0 ? all[0] : null;
        }

        public void BindPackVisual(string prefabPath, float height = 4.2f, string title = "")
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(prefabPath))
            {
                dragonModelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            }
#endif
            if (!string.IsNullOrEmpty(title)) bossDisplayName = title;
            targetHeight = Mathf.Max(1.8f, height);
            EnsureVisualRig();
        }

        public void ConfigureHealth(float hp)
        {
            maxHealth = Mathf.Max(100f, hp);
            currentHealth = maxHealth;
        }

        public void ConfigureDragon(DragonSpeciesType type, string title, float hp, float height, bool mainBoss, GameObject prefab = null)
        {
            species = type;
            bossDisplayName = title;
            maxHealth = Mathf.Max(100f, hp);
            currentHealth = maxHealth;
            targetHeight = Mathf.Max(1.8f, height);
            isMainVaultBoss = mainBoss;
            if (prefab != null) dragonModelPrefab = prefab;
            EnsureVisualRig();
        }

        private void Awake()
        {
            currentHealth = maxHealth;
            cavernAnchor = transform.position;
            anchorInitialized = true;
            awareness = GetComponent<DragonAwarenessSystem>() ?? gameObject.AddComponent<DragonAwarenessSystem>();
            EnsureVisualRig();
            PlayAnimState("Sleep", 0.05f);
        }

        private void Start()
        {
            if (isMainVaultBoss && CampaignStoryManager.Instance != null && CampaignStoryManager.Instance.DragonDefeated)
            {
                ApplySavedDeadPose();
            }
        }

        public void ApplySavedDeadPose()
        {
            currentHealth = 0f;
            chargingFireBreath = false;
            staggerTimer = 0f;
            awareness?.SetDefeated(updateCampaignFlag: isMainVaultBoss);
            DisableAllDragonColliders();
            if (eyeLightL != null) eyeLightL.enabled = false;
            if (eyeLightR != null) eyeLightR.enabled = false;
            FreezeDeadPoseNow();

            if (isMainVaultBoss)
            {
                GameObject seal = GameObject.Find("Vault_DragonSealBarrier");
                if (seal != null) seal.SetActive(false);
            }
        }

        private void DisableAllDragonColliders()
        {
            Collider[] allCols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < allCols.Length; i++)
            {
                if (allCols[i] != null) allCols[i].enabled = false;
            }
        }

        private void FreezeDeadPoseNow()
        {
            deathPoseFrozen = true;
            if (dragonAnim == null) return;
            dragonAnim.applyRootMotion = false;
            dragonAnim.speed = 1f;
            int dieHash = Animator.StringToHash("Die");
            if (dragonAnim.HasState(0, dieHash))
            {
                dragonAnim.Play(dieHash, 0, 0.92f);
                dragonAnim.Update(0f);
            }
            dragonAnim.speed = 0f;
            currentAnimState = "Die";
        }

        public void TakeMeleeDamage(float dmg, Vector3 attackerOrigin, bool isPickaxe)
        {
            if (IsDefeated || dmg <= 0f) return;
            ApplyDragonDamage(dmg, attackerOrigin, isGunHit: false);
        }

        public void TakeNonDragonSlayerHit(Vector3 attackerOrigin)
        {
            // Fallback for unarmed strikes (0 damage)
            if (IsDefeated) return;
            awareness?.ForceAwake(attackerOrigin);
            ProceduralVfxFactory.SpawnMiningSparks(transform.position + Vector3.up * 2.2f, new Color(0.85f, 0.92f, 1f, 1f));
            ProceduralSfx.PlayAtPoint("anvil", transform.position, 0.75f);
        }

        public void TakeRifleDamage(float dmg, Vector3 attackerOrigin, bool fromDragonSlayerGun = false)
        {
            if (IsDefeated) return;
            ApplyDragonDamage(dmg, attackerOrigin, isGunHit: fromDragonSlayerGun);
        }

        private void ApplyDragonDamage(float dmg, Vector3 attackerOrigin, bool isGunHit)
        {
            currentHealth = Mathf.Max(0f, currentHealth - Mathf.Max(1f, dmg));
            awareness?.ForceAwake(attackerOrigin);
            damageAccumForStagger += dmg;

            Vector3 hitFxPos = transform.position + Vector3.up * (targetHeight * 0.55f);
            ProceduralVfxFactory.SpawnMiningSparks(hitFxPos, isGunHit ? new Color(1f, 0.45f, 0.14f, 1f) : new Color(0.85f, 0.90f, 1f, 1f));
            if (isGunHit) ProceduralVfxFactory.SpawnFireIgnitionFlash(hitFxPos, 0.95f);
            ProceduralSfx.PlayAtPoint("zombie_hit", transform.position, 0.90f);

            if (damageAccumForStagger >= 130f && currentHealth > 0f)
            {
                damageAccumForStagger = 0f;
                staggerTimer = 0.72f;
                chargingFireBreath = false;
                PlayAnimState("Get Hit", 0.10f);
                ProceduralVfxFactory.SpawnTigerRoarShockwave(hitFxPos);
            }

            RefreshCached();
            UpdateBossPhaseAndHud();

            if (currentHealth <= 0f)
            {
                HandleDragonDefeated();
            }
        }

        private void HandleDragonDefeated()
        {
            chargingFireBreath = false;
            staggerTimer = 0f;
            deadSinceTime = Time.unscaledTime;
            deathPoseFrozen = false;
            awareness?.SetDefeated(updateCampaignFlag: isMainVaultBoss);
            DisableAllDragonColliders();

            if (dragonAnim != null)
            {
                dragonAnim.applyRootMotion = false;
                dragonAnim.speed = 1f;
                int dieHash = Animator.StringToHash("Die");
                if (dragonAnim.HasState(0, dieHash))
                {
                    dragonAnim.Play(dieHash, 0, 0f);
                }
                currentAnimState = "Die";
            }

            if (eyeLightL != null) eyeLightL.enabled = false;
            if (eyeLightR != null) eyeLightR.enabled = false;

            ProceduralVfxFactory.SpawnDragonFireballExplosion(transform.position + Vector3.up * 2.2f, GetSpeciesFlameColor());
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 2.5f, new Color(1f, 0.85f, 0.25f, 1f));
            ProceduralSfx.PlayAtPoint("victory", transform.position, 0.95f);
            cachedPlayer?.AddCameraImpulse(-3.4f, Random.Range(-1.6f, 1.6f), 1.6f);

            if (isMainVaultBoss)
            {
                CampaignStoryManager.Instance?.NotifyDragonDefeated();
                GameObject seal = GameObject.Find("Vault_DragonSealBarrier");
                if (seal != null)
                {
                    ProceduralVfxFactory.SpawnFireIgnitionFlash(seal.transform.position, 2.2f);
                    ProceduralVfxFactory.SpawnPickupSparkle(seal.transform.position, new Color(1f, 0.85f, 0.25f, 1f));
                    seal.SetActive(false);
                }

                // Ensure small vault treasure chest & signal rod shrine are active & illuminated behind the fallen last dragon
                AncientTreasureChest chest = FindAnyObjectByType<AncientTreasureChest>();
                if (chest != null)
                {
                    ProceduralVfxFactory.SpawnPickupSparkle(chest.transform.position + Vector3.up * 0.8f, new Color(1f, 0.88f, 0.25f, 1f));
                }

                cachedHud?.UpdateDragonBossBar(true, $"{bossDisplayName} SLAIN! TREASURE UNLOCKED", 0f, "CLAIM ANCIENT SIGNAL ROD AHEAD");
                cachedTracker?.ShowTransientMessage(
                    "THE LAST DRAGON IS SLAIN! Walk ahead into the Golden Vault to open the Small Treasure & claim the ANCIENT SIGNAL ROD (Last Signal Relic)!", 6.0f);
            }
            else
            {
                InventorySystem inv = cachedPlayer != null ? cachedPlayer.GetComponent<InventorySystem>() : FindAnyObjectByType<InventorySystem>();
                if (inv != null)
                {
                    inv.AddItemAmount(ItemId.RifleAmmo, 16);
                    inv.AddItemAmount(ItemId.Coin, 65);
                    inv.AddItemAmount(ItemId.Emerald, 1);
                }
                cachedHud?.UpdateDragonBossBar(false, string.Empty, 0f, string.Empty);
                cachedTracker?.ShowTransientMessage(
                    $"Slain {bossDisplayName}! +16 Ammo, +65 Gold Coins, +1 Emerald!", 4.0f);
            }
        }

        private void LateUpdate()
        {
            if (!IsDefeated || dragonAnim == null) return;

            if (deathPoseFrozen)
            {
                if (dragonAnim.speed != 0f) dragonAnim.speed = 0f;
                return;
            }

            // FourEvilDragonsHP Animator Controllers auto-transition out of Die back into Walk/Idle via ExitTime!
            // Capture the end of the Die clip and lock speed = 0 so the killed dragon stays permanently collapsed on the floor.
            AnimatorStateInfo st = dragonAnim.GetCurrentAnimatorStateInfo(0);
            float elapsed = Time.unscaledTime - deadSinceTime;
            bool finishedDie = st.IsName("Die") && st.normalizedTime >= 0.88f;
            bool leftDieEarly = !st.IsName("Die") && elapsed >= 0.25f;
            if (finishedDie || leftDieEarly || elapsed >= 2.1f)
            {
                FreezeDeadPoseNow();
            }
        }

        private void RefreshCached()
        {
            if (Time.unscaledTime < nextPlayerFindTime && cachedPlayer != null) return;
            nextPlayerFindTime = Time.unscaledTime + 0.85f;
            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonPlayerController>();
            if (cachedHud == null) cachedHud = FindAnyObjectByType<GameHUD>();
            if (cachedTracker == null) cachedTracker = FindAnyObjectByType<ObjectiveTracker>();
        }

        private void UpdateBossPhaseAndHud()
        {
            if (IsDefeated) return;
            float hpPct = maxHealth > 0f ? currentHealth / maxHealth : 0f;
            int nextPhase = hpPct <= 0.30f ? 3 : (hpPct <= 0.65f ? 2 : 1);
            if (nextPhase > bossPhase)
            {
                bossPhase = nextPhase;
                PlayAnimState("Scream", 0.12f);
                ProceduralVfxFactory.SpawnDragonPhaseAura(transform.position, GetSpeciesFlameColor());
                ProceduralSfx.PlayAtPoint("dragon_roar", transform.position, 0.95f);
                cachedPlayer?.AddCameraImpulse(-2.4f, Random.Range(-1.2f, 1.2f), 1.3f);
                string phaseAlert = bossPhase == 2
                    ? $"{bossDisplayName}: PHASE II — ENRAGED!"
                    : $"{bossDisplayName}: PHASE III — FINAL STAND!";
                cachedTracker?.ShowTransientMessage(phaseAlert, 3.4f);
            }

            if (cachedHud != null && awareness != null && awareness.State == DragonState.Awake)
            {
                string phaseTxt = bossPhase switch
                {
                    3 => "PHASE III: FINAL STAND",
                    2 => "PHASE II: ENRAGED",
                    _ => "PHASE I: AWAKENING"
                };
                cachedHud.UpdateDragonBossBar(true, bossDisplayName, hpPct, phaseTxt);
            }
        }

        private void Update()
        {
            if (awareness == null) return;
            RefreshCached();
            DragonState st = awareness.State;

            if (st != prevState)
            {
                if (st == DragonState.Suspicious)
                {
                    PlayIdleAnim();
                    ProceduralSfx.PlayAtPoint("zombie_hit", transform.position, 0.55f);
                    cachedTracker?.ShowTransientMessage($"{bossDisplayName} stirs... Keep quiet!", 2.4f);
                }
                else if (st == DragonState.Awake)
                {
                    PlayAnimState("Scream", 0.14f);
                    ProceduralVfxFactory.SpawnDragonPhaseAura(transform.position, GetSpeciesFlameColor());
                    ProceduralSfx.PlayAtPoint("dragon_roar", transform.position, 0.95f);
                    cachedPlayer?.AddCameraImpulse(-2.8f, Random.Range(-1.4f, 1.4f), 1.5f);
                    cachedTracker?.ShowTransientMessage(
                        $"{bossDisplayName} AWAKENS! Fight with Guns [5], Sword, or Pickaxe!", 3.8f);
                    UpdateBossPhaseAndHud();
                }
                else if (st == DragonState.Sleeping)
                {
                    PlayAnimState("Sleep", 0.25f);
                    cachedHud?.UpdateDragonBossBar(false, string.Empty, 1f, string.Empty);
                }
                prevState = st;
            }

            if (st == DragonState.Defeated) return;

            if (st == DragonState.Awake && Time.frameCount % 6 == 0)
            {
                UpdateBossPhaseAndHud();
            }

            if (staggerTimer > 0f) staggerTimer -= Time.deltaTime;

            smokeVfxTimer -= Time.deltaTime;
            if (smokeVfxTimer <= 0f)
            {
                smokeVfxTimer = st == DragonState.Awake ? 0.22f : 0.85f;
                Vector3 snout = headBone != null ? headBone.position + headBone.forward * 0.85f : transform.position + Vector3.up * (targetHeight * 0.45f);
                Color flameCol = GetSpeciesFlameColor();
                ProceduralVfxFactory.SpawnBurst("VFX_DragonNostrilSmoke", snout,
                    st == DragonState.Awake ? flameCol : new Color(0.38f, 0.30f, 0.26f, 0.65f),
                    new Color(0.14f, 0.12f, 0.12f, 0.15f),
                    count: st == DragonState.Awake ? 10 : 4, minSpeed: 0.9f, maxSpeed: 2.8f,
                    minSize: 0.18f, maxSize: 0.48f, lifetime: 0.9f, gravity: -0.28f, radius: 0.22f, additive: st == DragonState.Awake);
            }

            if (eyeLightL != null && eyeLightR != null)
            {
                bool glowing = st == DragonState.Suspicious || st == DragonState.Awake;
                eyeLightL.enabled = glowing;
                eyeLightR.enabled = glowing;
            }

            if (st == DragonState.Awake)
            {
                UpdateAwakeCombat();
            }
        }

        private void UpdateAwakeCombat()
        {
            FirstPersonPlayerController player = cachedPlayer;
            if (player == null || player.IsDead) return;
            if (staggerTimer > 0f) return;

            if (!anchorInitialized)
            {
                cavernAnchor = transform.position;
                anchorInitialized = true;
            }

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            if (toPlayer.sqrMagnitude > 0.1f)
            {
                Quaternion target = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                float turnSpeed = bossPhase == 3 ? 4.2f : (bossPhase == 2 ? 3.4f : 2.6f);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * turnSpeed);
            }

            if (Time.time >= nextPatrolPickTime)
            {
                nextPatrolPickTime = Time.time + (bossPhase == 3 ? 2.4f : 3.4f);
                Vector3 desiredLateral = Quaternion.Euler(0f, Random.Range(-72f, 72f), 0f) * toPlayer.normalized;
                float roamRad = isMainVaultBoss ? 6.2f : 4.2f;
                patrolOffset = new Vector3(
                    Mathf.Clamp(desiredLateral.x * 4.5f, -roamRad, roamRad),
                    0f,
                    Mathf.Clamp(desiredLateral.z * 4.5f, -roamRad, roamRad));
            }
            Vector3 goalPos = cavernAnchor + patrolOffset;
            goalPos.y = cavernAnchor.y;
            float moveSpeed = bossPhase == 3 ? 3.2f : (bossPhase == 2 ? 2.4f : 1.7f);
            float stepDist = Vector3.Distance(transform.position, goalPos);
            transform.position = Vector3.MoveTowards(transform.position, goalPos, moveSpeed * Time.deltaTime);

            if (roarCooldown > 0f) roarCooldown -= Time.deltaTime;
            if (breathTimer > 0f) breathTimer -= Time.deltaTime;
            if (wingBuffetCooldown > 0f) wingBuffetCooldown -= Time.deltaTime;

            float cdScale = bossPhase == 3 ? 0.55f : (bossPhase == 2 ? 0.78f : 1.0f);

            if (dist <= 5.2f && wingBuffetCooldown <= 0f)
            {
                wingBuffetCooldown = 4.6f * cdScale;
                WingBuffetAndLunge(player);
                return;
            }

            if (chargingFireBreath)
            {
                breathWindupTimer -= Time.deltaTime;
                if (Time.frameCount % 4 == 0)
                {
                    Vector3 mouth = headBone != null ? headBone.position : transform.position + Vector3.up * 2.2f;
                    ProceduralVfxFactory.SpawnFireIgnitionFlash(mouth, 0.85f);
                }
                if (breathWindupTimer <= 0f)
                {
                    chargingFireBreath = false;
                    breathTimer = fireBreathCooldown * cdScale;
                    FireBreathAttack(player);
                }
                return;
            }

            if (dist <= fireBreathRange && breathTimer <= 0f)
            {
                chargingFireBreath = true;
                breathWindupTimer = 0.60f;
                PlayFlameAttackAnim();
                ProceduralSfx.PlayAtPoint("dragon_roar", transform.position, 0.80f);
                return;
            }

            if (stepDist > 0.25f)
            {
                PlayAnimState(bossPhase >= 2 ? "Run" : "Walk", 0.20f);
            }
            else
            {
                PlayIdleAnim();
            }
        }

        private void WingBuffetAndLunge(FirstPersonPlayerController player)
        {
            PlayMeleeAttackAnim();
            ProceduralVfxFactory.SpawnTigerRoarShockwave(transform.position + Vector3.up * 1.8f);
            ProceduralSfx.PlayAtPoint("dragon_roar", transform.position, 0.90f);
            Vector3 away = (player.transform.position - transform.position);
            away.y = 0f;
            player.AddForwardImpulse(away.sqrMagnitude > 0.01f ? -0.9f : 0f);
            player.GetComponent<PlayerHealth>()?.TakeDamage(bossPhase >= 2 ? 18f : 14f, transform.position, $"Struck by {bossDisplayName}!");
            player.AddCameraImpulse(-2.2f, Random.Range(-1.1f, 1.1f), 1.1f);
        }

        private void FireBreathAttack(FirstPersonPlayerController player)
        {
            Vector3 mouth = headBone != null ? headBone.position + headBone.forward * 0.9f : transform.position + Vector3.up * (targetHeight * 0.55f) + transform.forward * 2.2f;
            Vector3 target = player.transform.position + Vector3.up * 1.1f;
            Vector3 dir = (target - mouth).normalized;
            Color fc = GetSpeciesFlameColor();

            ProceduralSfx.PlayAtPoint("dragon_roar", mouth, 0.95f);
            for (int step = 1; step <= 6; step++)
            {
                Vector3 p = mouth + dir * (step * 2.5f);
                ProceduralVfxFactory.SpawnFireIgnitionFlash(p, 1.55f);
                ProceduralVfxFactory.SpawnBurst("VFX_DragonFireCone", p,
                    fc, new Color(1f, 0.22f, 0.04f, 0.85f),
                    count: 14, minSpeed: 2.5f, maxSpeed: 6.5f, minSize: 0.38f, maxSize: 0.98f,
                    lifetime: 0.55f, gravity: -0.6f, radius: 0.35f * step, additive: true);
            }

            if (Physics.Raycast(mouth, dir, out RaycastHit hit, fireBreathRange + 1.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<FirstPersonPlayerController>() != null)
                {
                    ProceduralVfxFactory.SpawnDragonFireballExplosion(hit.point, fc);
                    player.GetComponent<PlayerHealth>()?.TakeDamage(20f, transform.position, $"Scorched by {bossDisplayName}'s Breath!");
                }
            }
        }

        private Color GetSpeciesFlameColor() => species switch
        {
            DragonSpeciesType.TerrorBringer => new Color(0.85f, 0.28f, 1f, 0.95f),
            DragonSpeciesType.SoulEater => new Color(0.28f, 0.82f, 1f, 0.95f),
            DragonSpeciesType.Nightmare => new Color(0.45f, 0.65f, 1f, 0.95f),
            _ => new Color(1f, 0.68f, 0.16f, 0.95f)
        };

        private void PlayIdleAnim()
        {
            if (species == DragonSpeciesType.SoulEater || species == DragonSpeciesType.Nightmare) PlayAnimState("Idle", 0.2f);
            else PlayAnimState("Idle01", 0.2f);
        }

        private void PlayFlameAttackAnim()
        {
            if (species == DragonSpeciesType.SoulEater) PlayAnimState("Fireball Shoot", 0.12f);
            else if (species == DragonSpeciesType.Nightmare) PlayAnimState("Horn Attack", 0.12f);
            else PlayAnimState("Flame Attack", 0.12f);
        }

        private void PlayMeleeAttackAnim()
        {
            if (species == DragonSpeciesType.SoulEater) PlayAnimState("Tail Attack", 0.12f);
            else PlayAnimState("Claw Attack", 0.12f);
        }

        private void PlayAnimState(string stateName, float fade)
        {
            if (dragonAnim == null || string.IsNullOrEmpty(stateName) || currentAnimState == stateName) return;
            int hash = Animator.StringToHash(stateName);
            if (dragonAnim.HasState(0, hash))
            {
                dragonAnim.CrossFade(hash, fade, 0);
                currentAnimState = stateName;
            }
        }

        public void EnsureVisualRig()
        {
            // Remove legacy procedural block rig if we can swap in the real FourEvilDragonsHP prefab
            Transform oldBlockRig = transform.Find("DragonVisualRig");
            Transform existingModel = transform.Find("DragonModelVisual");
            if (existingModel != null)
            {
                visualRig = existingModel;
                dragonAnim = existingModel.GetComponentInChildren<Animator>(true);
                if (dragonAnim != null) dragonAnim.applyRootMotion = false;
                headBone = FindHeadBone(existingModel);
                return;
            }

            if (dragonModelPrefab == null)
            {
#if UNITY_EDITOR
                dragonModelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GetDefaultPrefabPath(species));
#endif
            }

            if (dragonModelPrefab != null)
            {
                if (oldBlockRig != null)
                {
                    if (Application.isPlaying) Destroy(oldBlockRig.gameObject);
                    else DestroyImmediate(oldBlockRig.gameObject);
                }

                GameObject model = Instantiate(dragonModelPrefab, transform, false);
                model.name = "DragonModelVisual";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;

                Collider[] cols = model.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] == null) continue;
                    if (Application.isPlaying) Destroy(cols[i]); else DestroyImmediate(cols[i]);
                }

                EnsureDragonUrpMaterials(model);
                SkinnedMeshRenderer[] smrs = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int i = 0; i < smrs.Length; i++) if (smrs[i] != null) smrs[i].updateWhenOffscreen = true;

                Bounds b = MeasureBoundsSafe(model);
                float scale = targetHeight / Mathf.Max(0.25f, b.size.y);
                model.transform.localScale = Vector3.one * scale;
                Bounds fitted = MeasureBoundsSafe(model);
                model.transform.position += new Vector3(0f, transform.position.y - fitted.min.y, 0f);

                visualRig = model.transform;
                dragonAnim = model.GetComponentInChildren<Animator>(true);
                if (dragonAnim != null) dragonAnim.applyRootMotion = false;
                headBone = FindHeadBone(visualRig);

                if (GetComponent<BoxCollider>() == null)
                {
                    BoxCollider hitCol = gameObject.AddComponent<BoxCollider>();
                    hitCol.center = new Vector3(0f, targetHeight * 0.45f, 0f);
                    hitCol.size = new Vector3(targetHeight * 1.1f, targetHeight * 0.9f, targetHeight * 1.8f);
                }
                return;
            }
        }

        private static string GetDefaultPrefabPath(DragonSpeciesType t) => t switch
        {
            DragonSpeciesType.TerrorBringer => "Assets/FourEvilDragonsHP/Prefab/DragonTerrorBringer/Purple.prefab",
            DragonSpeciesType.SoulEater => "Assets/FourEvilDragonsHP/Prefab/DragonSoulEater/Blue.prefab",
            DragonSpeciesType.Nightmare => "Assets/FourEvilDragonsHP/Prefab/DragonNightmare/DarkBlue.prefab",
            _ => "Assets/FourEvilDragonsHP/Prefab/DragonUsurper/Red.prefab"
        };

        private static Transform FindHeadBone(Transform root)
        {
            if (root == null) return null;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name.IndexOf("Head", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return all[i];
            }
            return root;
        }

        private static Bounds MeasureBoundsSafe(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 2f);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) if (rs[i] != null) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private static void EnsureDragonUrpMaterials(GameObject go)
        {
            Shader urp = Shader.Find("Universal Render Pipeline/Lit");
            if (urp == null) return;
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null) continue;
                Material[] mats = rs[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null || mat.shader == null || mat.shader.name.Contains("Universal")) continue;
                    Texture tex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                    Texture bump = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                    mat.shader = urp;
                    if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    if (bump != null && mat.HasProperty("_BumpMap")) { mat.SetTexture("_BumpMap", bump); mat.EnableKeyword("_NORMALMAP"); }
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.38f);
                }
            }
        }
    }
}
