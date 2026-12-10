using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    public enum AnimalSpecies
    {
        Hen = 0,
        Horse = 1,
        Tiger = 2
    }

    /// <summary>
    /// Island wildlife powered by Animals FREE Low Poly animated prefabs (Hens, Horses, Cave Tiger).
    /// - All wild animals fight back when provoked (and the Cave Tiger actively patrols & guards its cave).
    /// - Horses can be tamed ([E] or Mango), mounted & ridden/galloped across terrain ([E]/[R]),
    ///   carry cargo in visual Saddlebags ([B]/[N]), follow/stay ([F]), and board/ride on the Boat!
    /// </summary>
    public class WildAnimalAI : MonoBehaviour, IInteractable
    {
        private const int MaxSaddlebagCapacity = 24;

        private static readonly ItemId[] SaddlebagItemOrder =
        {
            ItemId.IronOre,
            ItemId.IronIngot,
            ItemId.Wood,
            ItemId.Mango,
            ItemId.RawMeat,
            ItemId.CookedMeat,
            ItemId.RawFish,
            ItemId.CookedFish,
            ItemId.LeatherPelt,
            ItemId.Medkit,
            ItemId.Coin
        };

        [Header("Species & Stats")]
        [SerializeField] private AnimalSpecies species = AnimalSpecies.Hen;
        [SerializeField] private float maxHealth = 45f;
        [SerializeField] private float patrolSpeed = 1.6f;
        [SerializeField] private float chargeSpeed = 5.2f;
        [SerializeField] private float leashRadius = 18f;
        [SerializeField] private float attackDamage = 8f;
        [SerializeField] private bool stationaryInCave = false;
        [SerializeField] private GameObject customAnimalPrefab;

        private float currentHealth;
        private bool dead;
        private bool isTamed;
        private bool isFollowing;
        private bool isOnBoat;
        private bool isMounted;
        private bool isGalloping;
        private int tameSteps;
        private Vector3 homeCenter;
        private Vector3 roamTarget;
        private float roamWait;
        private float alertTimer;
        private float attackCooldown;
        private float tigerRoarCooldown;
        private float stuckTimer;
        private Transform visualRoot;
        private Transform riderSeatPoint;
        private GameObject saddlebagVisualRoot;
        private Animator animalAnimator;
        private Vector3 defaultVisualScale = Vector3.one;
        private IslandBoatController boardedBoat;
        private FirstPersonPlayerController mountedRider;
        private CharacterController mountedRiderCc;
        private float mountCooldown;
        private float horseVerticalVel;
        private bool horseGrounded = true;
        private float gallopDustTimer;
        private float animVert;
        private float animState;
        private float currentMountedSpeed;
        private float currentMountedTurnRate;
        private Transform saddlePackLeft;
        private Transform saddlePackRight;
        private float eggCooldown;
        private HenEggPickup activeEgg;

        private readonly Dictionary<ItemId, int> saddlebagCargo = new Dictionary<ItemId, int>();

        // Cached runtime lookups to avoid per-frame FindAnyObjectByType
        private FirstPersonPlayerController cachedPlayer;
        private ObjectiveTracker cachedTracker;
        private InventorySystem cachedInventory;
        private float nextCacheRefreshTime;

        public AnimalSpecies Species => species;
        public bool IsDead => dead;
        public bool IsTamed => isTamed;
        public bool IsFollowing => isFollowing;
        public bool IsOnBoat => isOnBoat;
        public bool IsMounted => isMounted;
        public bool IsGalloping => isMounted && isGalloping;
        public Transform RiderSeatPoint => riderSeatPoint;
        public int SaddlebagCount
        {
            get
            {
                int total = 0;
                foreach (var kv in saddlebagCargo) total += kv.Value;
                return total;
            }
        }

        public string InteractionPrompt
        {
            get
            {
                if (dead || isOnBoat || isMounted) return string.Empty;
                if (species == AnimalSpecies.Hen)
                {
                    return eggCooldown <= 0f ? "Collect Fresh Egg from Hen [E] (+18 HP)" : string.Empty;
                }
                if (species != AnimalSpecies.Horse) return string.Empty;
                RefreshCachedRefs();

                if (!isTamed)
                {
                    if (cachedInventory != null && cachedInventory.HasItem(ItemId.Mango))
                    {
                        return "Tame Wild Horse with Mango [E]";
                    }
                    return $"Calm & Tame Wild Horse [E] ({tameSteps}/2)";
                }

                int cargo = SaddlebagCount;
                string mode = isFollowing ? "Following" : "Waiting";
                return $"Tamed Horse ({mode}) — Mount & Ride [E/R]  |  Follow [F]  |  Saddlebag {cargo}/{MaxSaddlebagCapacity} [B/N]";
            }
        }

        public void Configure(AnimalSpecies kind, Vector3 zoneCenter, float zoneRad, GameObject optionalPrefab = null, bool stayInCave = false)
        {
            species = kind;
            homeCenter = zoneCenter;
            leashRadius = Mathf.Max(4f, zoneRad);
            customAnimalPrefab = optionalPrefab;
            stationaryInCave = stayInCave;
            ApplySpeciesStats();
            BuildVisualIfNeeded();
            PickRoamTarget();
        }

        private void ApplySpeciesStats()
        {
            switch (species)
            {
                case AnimalSpecies.Tiger:
                    maxHealth = 140f;
                    patrolSpeed = 2.0f;
                    chargeSpeed = 5.9f;
                    attackDamage = 18f;
                    break;
                case AnimalSpecies.Horse:
                    maxHealth = 95f;
                    patrolSpeed = 2.2f;
                    chargeSpeed = 6.2f;
                    attackDamage = 14f;
                    break;
                default: // Hen
                    maxHealth = 38f;
                    patrolSpeed = 1.45f;
                    chargeSpeed = 3.6f;
                    attackDamage = 4f;
                    break;
            }
            currentHealth = maxHealth;
        }

        private void Awake()
        {
            if (homeCenter == Vector3.zero) homeCenter = transform.position;
            ApplySpeciesStats();
            BuildVisualIfNeeded();
            PickRoamTarget();
        }

        private void RefreshCachedRefs()
        {
            if (Time.unscaledTime < nextCacheRefreshTime && cachedPlayer != null) return;
            nextCacheRefreshTime = Time.unscaledTime + 0.8f;
            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonPlayerController>();
            if (cachedTracker == null) cachedTracker = FindAnyObjectByType<ObjectiveTracker>();
            if (cachedInventory == null) cachedInventory = FindAnyObjectByType<InventorySystem>();
        }

        private void Update()
        {
            if (dead) return;

            RefreshCachedRefs();
            if (attackCooldown > 0f) attackCooldown -= Time.deltaTime;
            if (alertTimer > 0f) alertTimer -= Time.deltaTime;
            if (tigerRoarCooldown > 0f) tigerRoarCooldown -= Time.deltaTime;
            if (mountCooldown > 0f) mountCooldown -= Time.deltaTime;
            if (eggCooldown > 0f) eggCooldown -= Time.deltaTime;

            if (species == AnimalSpecies.Hen && alertTimer <= 0f && eggCooldown <= 0f && activeEgg == null && Random.value < Time.deltaTime * 0.08f)
            {
                eggCooldown = 28f;
                activeEgg = HenEggPickup.SpawnAt(transform.position - transform.forward * 0.35f);
            }

            if (isOnBoat)
            {
                if (boardedBoat != null)
                {
                    Transform cargo = boardedBoat.HorseCargoPoint;
                    if (cargo != null)
                    {
                        transform.position = cargo.position;
                        transform.rotation = Quaternion.Euler(0f, cargo.eulerAngles.y, 0f);
                    }
                }
                EnforceHorseRigProportions();
                UpdateAnimator(0f, 0f, 0.85f);
                return;
            }

            if (isMounted)
            {
                UpdateMountedHorse();
                EnforceHorseRigProportions();
                return;
            }

            FirstPersonPlayerController player = cachedPlayer;
            float distToPlayer = player != null
                ? Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(player.transform.position.x, player.transform.position.z))
                : 999f;

            // Nearby Horse quick keys while standing close on foot: [F] Follow/Stay, [R] Mount, [B]/[N] Saddlebag
            if (species == AnimalSpecies.Horse && isTamed && player != null && !player.IsInBoat && !player.IsInHorse && distToPlayer <= 4.5f)
            {
                bool allowInput = GameStateManager.Instance == null || GameStateManager.Instance.IsGameplayInputAllowed;
                if (allowInput)
                {
                    if (ReadKeyPressed(KeyCode.R) && mountCooldown <= 0f)
                    {
                        MountRider(player);
                        return;
                    }
                    if (ReadKeyPressed(KeyCode.F))
                    {
                        ToggleFollowMode();
                    }
                    if (ReadKeyPressed(KeyCode.B))
                    {
                        HandleSaddlebagSmartPress();
                    }
                    else if (ReadKeyPressed(KeyCode.N))
                    {
                        WithdrawAllFromSaddlebags();
                    }
                }
            }

            // Tamed Horse behavior: follow player cleanly on foot
            if (species == AnimalSpecies.Horse && isTamed)
            {
                if (isFollowing && player != null && !player.IsInBoat && !player.IsInHorse)
                {
                    Vector3 toPlayer = player.transform.position - transform.position;
                    toPlayer.y = 0f;
                    float d = toPlayer.magnitude;
                    if (d > 3.2f)
                    {
                        float followSpeed = d > 7.5f ? chargeSpeed : patrolSpeed * 1.45f;
                        MoveOnTerrain(toPlayer.normalized, followSpeed, runAnim: d > 7.5f, checkObstacles: true);
                        return;
                    }
                }
                UpdateAnimator(0f, 0f);
                return;
            }

            // Cave Tiger prowls smoothly inside/around its cavern & defends territory fiercely
            if (species == AnimalSpecies.Tiger && stationaryInCave)
            {
                bool playerInCaveZone = player != null && !player.IsInBoat && distToPlayer <= 11.5f;
                if (playerInCaveZone || alertTimer > 0f)
                {
                    if (player != null)
                    {
                        if (tigerRoarCooldown <= 0f && distToPlayer <= 10.5f)
                        {
                            tigerRoarCooldown = 4.2f;
                            ProceduralVfxFactory.SpawnTigerRoarShockwave(transform.position + Vector3.up * 0.85f);
                            ProceduralSfx.PlayAtPoint("zombie_hit", transform.position, 0.72f);
                        }

                        Vector3 toPlayer = player.transform.position - transform.position;
                        toPlayer.y = 0f;
                        float d = toPlayer.magnitude;
                        float distFromCave = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(homeCenter.x, homeCenter.z));
                        if (d > 1.95f && distFromCave < leashRadius)
                        {
                            MoveOnTerrain(toPlayer.normalized, chargeSpeed * 0.90f, runAnim: true, checkObstacles: true);
                        }
                        else
                        {
                            if (toPlayer.sqrMagnitude > 0.01f)
                            {
                                Quaternion look = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                                transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 7f);
                            }
                            UpdateAnimator(0f, 0f);
                            if (d <= 2.45f && attackCooldown <= 0f)
                            {
                                AttackPlayer(player, "Mauled by the Cave Tiger!");
                            }
                        }
                        return;
                    }
                }

                // Active cave prowl loop so the Tiger moves naturally without getting stuck on a wall
                Vector3 toCaveRoam = roamTarget - transform.position;
                toCaveRoam.y = 0f;
                if (toCaveRoam.magnitude < 0.75f)
                {
                    UpdateAnimator(0f, 0f);
                    roamWait -= Time.deltaTime;
                    if (roamWait <= 0f)
                    {
                        PickRoamTarget();
                    }
                }
                else
                {
                    MoveOnTerrain(toCaveRoam.normalized, patrolSpeed * 0.8f, runAnim: false, checkObstacles: true);
                }
                return;
            }

            // Provoked wild Horse or Hen fights back!
            if (alertTimer > 0f && player != null && !player.IsInBoat)
            {
                Vector3 toPlayer = player.transform.position - transform.position;
                toPlayer.y = 0f;
                float d = toPlayer.magnitude;
                float distFromHome = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(homeCenter.x, homeCenter.z));

                float strikeRange = species == AnimalSpecies.Horse ? 2.15f : 1.55f;
                if (d > strikeRange && distFromHome < leashRadius)
                {
                    MoveOnTerrain(toPlayer.normalized, chargeSpeed, runAnim: true, checkObstacles: true);
                }
                else
                {
                    if (toPlayer.sqrMagnitude > 0.01f)
                    {
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), Time.deltaTime * 7.5f);
                    }
                    UpdateAnimator(0f, 0f);
                    if (d <= strikeRange + 0.35f && attackCooldown <= 0f)
                    {
                        string msg = species == AnimalSpecies.Horse ? "Kicked by an angry Wild Horse!" : "Pecked by a fierce Island Hen!";
                        AttackPlayer(player, msg);
                    }
                }
                return;
            }

            // Calm roaming across the grassy meadow
            Vector3 toTarget = roamTarget - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude < 0.9f)
            {
                UpdateAnimator(0f, 0f);
                roamWait -= Time.deltaTime;
                if (roamWait <= 0f) PickRoamTarget();
            }
            else
            {
                MoveOnTerrain(toTarget.normalized, patrolSpeed, runAnim: false, checkObstacles: true);
            }
        }

        private void UpdateMountedHorse()
        {
            if (mountedRider == null || mountedRider.IsDead)
            {
                DismountRider();
                return;
            }

            bool allowInput = GameStateManager.Instance == null || GameStateManager.Instance.IsGameplayInputAllowed;
            if (!allowInput)
            {
                isGalloping = false;
                currentMountedSpeed = Mathf.MoveTowards(currentMountedSpeed, 0f, 18f * Time.deltaTime);
                currentMountedTurnRate = 0f;
                UpdateAnimator(0f, 0f, 1f);
                return;
            }

            if (mountCooldown <= 0f && (ReadKeyPressed(KeyCode.E) || ReadKeyPressed(KeyCode.R)))
            {
                DismountRider();
                return;
            }

            if (ReadKeyPressed(KeyCode.B))
            {
                HandleSaddlebagSmartPress();
            }
            else if (ReadKeyPressed(KeyCode.N))
            {
                WithdrawAllFromSaddlebags();
            }

            Vector2 moveIn = ReadMoveInput();
            bool wantGallop = ReadSprintHeld() && moveIn.y > 0.1f;
            isGalloping = wantGallop;

            // Smooth rudder/rein steering (works smoothly alongside mouselook without snapping)
            float desiredTurnRate = Mathf.Abs(moveIn.x) > 0.05f ? moveIn.x * (wantGallop ? 98f : 122f) : 0f;
            currentMountedTurnRate = Mathf.MoveTowards(currentMountedTurnRate, desiredTurnRate, 320f * Time.deltaTime);
            if (Mathf.Abs(currentMountedTurnRate) > 0.1f)
            {
                transform.Rotate(0f, currentMountedTurnRate * Time.deltaTime, 0f, Space.World);
            }

            // Jump on Space (consumes small stamina if available)
            if (horseGrounded && ReadJumpPressed())
            {
                if (mountedRider == null || mountedRider.TryConsumeStamina(0.10f))
                {
                    horseVerticalVel = 6.6f;
                    horseGrounded = false;
                    ProceduralSfx.PlayAtPoint("footstep", transform.position, 0.55f);
                    ProceduralVfxFactory.SpawnHorseGallopDust(transform.position + Vector3.up * 0.12f, isJump: true);
                }
            }

            float desiredSpeed = 0f;
            if (moveIn.y > 0.05f)
            {
                desiredSpeed = (wantGallop ? 12.6f : 6.4f) * moveIn.y;
            }
            else if (moveIn.y < -0.05f)
            {
                desiredSpeed = 3.5f * moveIn.y;
                isGalloping = false;
            }

            float accelRate = Mathf.Abs(desiredSpeed) > Mathf.Abs(currentMountedSpeed) ? 24f : 28f;
            currentMountedSpeed = Mathf.MoveTowards(currentMountedSpeed, desiredSpeed, accelRate * Time.deltaTime);
            float targetSpeed = currentMountedSpeed;

            Vector3 desiredStep = transform.forward * (targetSpeed * Time.deltaTime);
            if (desiredStep.sqrMagnitude > 0.00001f)
            {
                Vector3 dir = desiredStep.normalized;
                float dist = desiredStep.magnitude;
                if (Physics.SphereCast(transform.position + Vector3.up * 0.85f, 0.48f, dir, out RaycastHit wallHit, dist + 0.45f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (IsObstacleCollider(wallHit.collider))
                    {
                        Vector3 slide = Vector3.ProjectOnPlane(dir, new Vector3(wallHit.normal.x, 0f, wallHit.normal.z));
                        dir = slide.sqrMagnitude > 0.001f ? slide.normalized : Vector3.zero;
                        desiredStep = dir * (dist * 0.65f);
                    }
                }
            }

            Vector3 next = transform.position + desiredStep;
            float groundY = SampleGroundElevation(next);

            // Prevent riding into deep ocean water; allow shallow wading up to knee-deep water
            if (groundY >= -0.45f)
            {
                transform.position = new Vector3(next.x, transform.position.y, next.z);
            }
            else
            {
                groundY = SampleGroundElevation(transform.position);
                targetSpeed = 0f;
            }

            if (!horseGrounded)
            {
                horseVerticalVel -= 18.5f * Time.deltaTime;
                float nextY = transform.position.y + horseVerticalVel * Time.deltaTime;
                if (nextY <= groundY + 0.04f)
                {
                    nextY = groundY;
                    horseVerticalVel = 0f;
                    horseGrounded = true;
                    ProceduralVfxFactory.SpawnHorseGallopDust(transform.position + Vector3.up * 0.08f, isJump: true);
                }
                transform.position = new Vector3(transform.position.x, nextY, transform.position.z);
            }
            else
            {
                transform.position = new Vector3(transform.position.x, Mathf.Lerp(transform.position.y, groundY, Time.deltaTime * 18f), transform.position.z);
            }

            if (Mathf.Abs(targetSpeed) > 1.2f && horseGrounded)
            {
                gallopDustTimer -= Time.deltaTime;
                if (gallopDustTimer <= 0f)
                {
                    gallopDustTimer = isGalloping ? 0.16f : 0.34f;
                    ProceduralVfxFactory.SpawnHorseGallopDust(transform.position - transform.forward * 0.55f + Vector3.up * 0.08f, isJump: false);
                }
            }

            float speedAbs = Mathf.Abs(targetSpeed);
            float vAnim = speedAbs > 0.25f ? Mathf.Clamp01(speedAbs / 6.4f) : (Mathf.Abs(currentMountedTurnRate) > 18f ? 0.38f : 0f);
            float sAnim = isGalloping ? Mathf.Clamp01((speedAbs - 6.0f) / 6.0f) : 0f;
            float animSpd = !horseGrounded ? 0.45f : (isGalloping ? 1.32f : (speedAbs > 0.25f ? 1.05f : 1.0f));
            UpdateAnimator(vAnim, sAnim, animSpd);
        }

        private void LateUpdate()
        {
            if (species != AnimalSpecies.Horse || dead) return;
            EnforceHorseRigProportions();

            if (isOnBoat && boardedBoat != null)
            {
                Transform cargo = boardedBoat.HorseCargoPoint;
                if (cargo != null)
                {
                    transform.position = cargo.position;
                    transform.rotation = Quaternion.Euler(0f, cargo.eulerAngles.y, 0f);
                }
            }
            else if (isMounted && mountedRider != null && riderSeatPoint != null)
            {
                // Keep rider positioned cleanly atop saddle WITHOUT parenting under Horse hierarchy (prevents bone/scale distortion)
                if (mountedRider.transform.parent != null) mountedRider.transform.SetParent(null, true);
                mountedRider.transform.localScale = Vector3.one;
                mountedRider.transform.position = riderSeatPoint.position;
            }
        }

        private void EnforceHorseRigProportions()
        {
            if (transform.localScale != Vector3.one) transform.localScale = Vector3.one;
            if (visualRoot != null && defaultVisualScale != Vector3.zero && visualRoot.localScale != defaultVisualScale)
            {
                visualRoot.localScale = defaultVisualScale;
            }
        }

        private void MountRider(FirstPersonPlayerController player)
        {
            if (player == null || dead || species != AnimalSpecies.Horse || !isTamed || isOnBoat || isMounted) return;
            if (player.IsInBoat || player.IsInHorse) return;

            EnsureRiderSeatPoint();
            EnforceHorseRigProportions();
            mountedRider = player;
            mountedRiderCc = player.GetComponent<CharacterController>();
            isMounted = true;
            isGalloping = false;
            currentMountedSpeed = 0f;
            currentMountedTurnRate = 0f;
            horseVerticalVel = 0f;
            horseGrounded = true;
            mountCooldown = 0.35f;

            player.SetHorseRiding(true, this);
            if (mountedRiderCc != null) mountedRiderCc.enabled = false;

            player.transform.SetParent(null, true);
            player.transform.localScale = Vector3.one;
            player.transform.position = riderSeatPoint.position;
            player.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.55f);
            ProceduralVfxFactory.SpawnHorseGallopDust(transform.position + Vector3.up * 0.2f, isJump: true);
            cachedTracker?.ShowTransientMessage(
                "Horse Mounted! W/S Move • A/D Steer • Shift Gallop • Space Jump • [B]/[N] Saddlebag • [E/R] Dismount", 3.6f);
        }

        public void DismountRider()
        {
            if (!isMounted) return;
            isMounted = false;
            isGalloping = false;
            currentMountedSpeed = 0f;
            currentMountedTurnRate = 0f;
            mountCooldown = 0.35f;

            if (mountedRider != null)
            {
                Vector3 dropPos = transform.position + transform.right * 1.55f;
                float groundY = SampleGroundElevation(dropPos);
                if (groundY < 0.1f)
                {
                    dropPos = transform.position - transform.right * 1.55f;
                    groundY = SampleGroundElevation(dropPos);
                }
                if (groundY < 0.1f)
                {
                    dropPos = transform.position;
                    groundY = Mathf.Max(0.25f, SampleGroundElevation(dropPos));
                }
                dropPos.y = groundY + 0.18f;

                mountedRider.transform.SetParent(null, true);
                mountedRider.transform.localScale = Vector3.one;
                mountedRider.transform.position = dropPos;

                if (mountedRiderCc != null) mountedRiderCc.enabled = true;
                mountedRider.SetHorseRiding(false, null);
                mountedRider = null;
                mountedRiderCc = null;
            }

            EnforceHorseRigProportions();
            UpdateAnimator(0f, 0f, 1f);
            ProceduralSfx.PlayAtPoint("footstep", transform.position, 0.5f);
            cachedTracker?.ShowTransientMessage("Dismounted Horse.", 1.8f);
        }

        private void ToggleFollowMode()
        {
            isFollowing = !isFollowing;
            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.45f);
            cachedTracker?.ShowTransientMessage(
                isFollowing
                    ? "Tamed Horse is following you! Walk near your Boat to carry it across islands."
                    : "Tamed Horse will stay right here.", 2.6f);
        }

        private void HandleSaddlebagSmartPress()
        {
            int packed = DepositGatherablesToSaddlebag();
            if (packed > 0) return;

            if (SaddlebagCount > 0)
            {
                WithdrawAllFromSaddlebags();
            }
            else
            {
                cachedTracker?.ShowTransientMessage(
                    "Horse Saddlebag is empty (0/24). Carry Wood, Ore, Ingots, Mangoes, Meat, or Medkits and press [B] to pack!", 2.8f);
            }
        }

        private int DepositGatherablesToSaddlebag()
        {
            RefreshCachedRefs();
            if (cachedInventory == null) return 0;

            int currentTotal = SaddlebagCount;
            int spaceLeft = MaxSaddlebagCapacity - currentTotal;
            if (spaceLeft <= 0)
            {
                cachedTracker?.ShowTransientMessage($"Saddlebag full ({currentTotal}/{MaxSaddlebagCapacity})! Press [N] to unpack items.", 2.4f);
                return 0;
            }

            int added = 0;
            for (int i = 0; i < SaddlebagItemOrder.Length && spaceLeft > 0; i++)
            {
                ItemId id = SaddlebagItemOrder[i];
                int held = cachedInventory.GetCount(id);
                if (held <= 0) continue;

                // Keep 1 Mango or Medkit on player if only holding 1, otherwise pack up to half or available space
                int toTake = Mathf.Min(held, spaceLeft);
                if (toTake <= 0) continue;

                cachedInventory.RemoveItemAmount(id, toTake);
                if (!saddlebagCargo.ContainsKey(id)) saddlebagCargo[id] = 0;
                saddlebagCargo[id] += toTake;
                added += toTake;
                spaceLeft -= toTake;
            }

            if (added > 0)
            {
                UpdateSaddlebagVisual();
                ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.6f);
                ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 1.1f, new Color(1f, 0.82f, 0.35f, 0.95f));
                cachedTracker?.ShowTransientMessage(
                    $"Packed +{added} items into Horse Saddlebag ({SaddlebagCount}/{MaxSaddlebagCapacity})! [N] Unpack All", 2.8f);
            }
            return added;
        }

        private void WithdrawAllFromSaddlebags()
        {
            RefreshCachedRefs();
            if (cachedInventory == null || SaddlebagCount <= 0) return;

            int unpacked = 0;
            List<ItemId> keys = new List<ItemId>(saddlebagCargo.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                ItemId id = keys[i];
                int count = saddlebagCargo[id];
                if (count > 0)
                {
                    cachedInventory.AddItemAmount(id, count);
                    unpacked += count;
                }
            }
            saddlebagCargo.Clear();
            UpdateSaddlebagVisual();

            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.6f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 1.1f, new Color(0.45f, 0.95f, 1f, 0.95f));
            cachedTracker?.ShowTransientMessage($"Unpacked +{unpacked} items from Horse Saddlebag to your pack!", 2.6f);
        }

        private void AttackPlayer(FirstPersonPlayerController player, string deathBanner)
        {
            attackCooldown = species == AnimalSpecies.Hen ? 1.25f : 1.55f;
            if (species == AnimalSpecies.Tiger)
            {
                ProceduralVfxFactory.SpawnTigerRoarShockwave(transform.position + Vector3.up * 0.85f);
            }
            PlayerHealth hp = player.GetComponent<PlayerHealth>();
            hp?.TakeDamage(attackDamage, transform.position, deathBanner);
            ProceduralSfx.PlayAtPoint("zombie_hit", transform.position, species == AnimalSpecies.Hen ? 0.38f : 0.72f);
        }

        private bool IsObstacleCollider(Collider col)
        {
            if (col == null || col is TerrainCollider) return false;
            if (col.transform == transform || col.transform.IsChildOf(transform)) return false;
            if (col.GetComponentInParent<FirstPersonPlayerController>() != null) return false;
            if (col.GetComponentInParent<WildAnimalAI>() != null) return false;
            return true;
        }

        private void MoveOnTerrain(Vector3 moveDir, float speed, bool runAnim, bool checkObstacles)
        {
            if (moveDir.sqrMagnitude < 0.001f)
            {
                UpdateAnimator(0f, 0f);
                return;
            }

            Vector3 finalDir = new Vector3(moveDir.x, 0f, moveDir.z).normalized;
            float stepDist = speed * Time.deltaTime;

            if (checkObstacles)
            {
                float probeRadius = species == AnimalSpecies.Hen ? 0.28f : 0.48f;
                Vector3 rayOrigin = transform.position + Vector3.up * 0.75f;
                if (Physics.SphereCast(rayOrigin, probeRadius, finalDir, out RaycastHit hit, stepDist + 0.55f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (IsObstacleCollider(hit.collider))
                    {
                        Vector3 wallNormalFlat = new Vector3(hit.normal.x, 0f, hit.normal.z);
                        if (wallNormalFlat.sqrMagnitude > 0.001f)
                        {
                            Vector3 slideDir = Vector3.ProjectOnPlane(finalDir, wallNormalFlat.normalized);
                            if (slideDir.sqrMagnitude > 0.02f)
                            {
                                finalDir = slideDir.normalized;
                            }
                            else
                            {
                                // Steer perpendicular away from tight corner and pick fresh roam spot
                                Vector3 cross = Vector3.Cross(wallNormalFlat.normalized, Vector3.up);
                                finalDir = cross;
                                stuckTimer += Time.deltaTime;
                                if (stuckTimer > 0.45f)
                                {
                                    stuckTimer = 0f;
                                    PickRoamTarget();
                                    UpdateAnimator(0f, 0f);
                                    return;
                                }
                            }
                        }
                    }
                }
                else
                {
                    stuckTimer = 0f;
                }
            }

            Vector3 next = transform.position + finalDir * stepDist;
            Terrain t = Terrain.activeTerrain;
            if (t != null)
            {
                float groundY = t.SampleHeight(next) + t.transform.position.y;
                if (groundY >= 0.42f)
                {
                    next.y = groundY;
                    transform.position = next;
                }
                else
                {
                    PickRoamTarget();
                    UpdateAnimator(0f, 0f);
                    return;
                }
            }
            else
            {
                transform.position = next;
            }

            Quaternion look = Quaternion.LookRotation(finalDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 6.5f);
            UpdateAnimator(1f, runAnim ? 1f : 0f);
        }

        private static float SampleGroundElevation(Vector3 worldPos)
        {
            Terrain t = Terrain.activeTerrain;
            if (t != null)
            {
                return t.SampleHeight(worldPos) + t.transform.position.y;
            }
            return worldPos.y;
        }

        private void UpdateAnimator(float targetVert, float targetState, float speedMultiplier = 1f)
        {
            if (animalAnimator == null) return;
            animVert = Mathf.MoveTowards(animVert, targetVert, Time.deltaTime * 6f);
            animState = Mathf.MoveTowards(animState, targetState, Time.deltaTime * 5.5f);
            animalAnimator.SetFloat("Vert", animVert);
            animalAnimator.SetFloat("State", animState);
            animalAnimator.speed = Mathf.Clamp(speedMultiplier, 0.35f, 1.8f);
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (dead || isOnBoat || isMounted || interactor == null) return false;
            if (species == AnimalSpecies.Hen) return eggCooldown <= 0f;
            return species == AnimalSpecies.Horse;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;

            RefreshCachedRefs();

            if (species == AnimalSpecies.Hen)
            {
                eggCooldown = 28f;
                interactor.Inventory?.AddItemAmount(ItemId.Egg, 1);
                ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.55f);
                ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 0.45f, new Color(1f, 0.94f, 0.72f, 0.95f));
                CampaignStoryManager.Instance?.NotifyWildsProgress();
                cachedTracker?.ShowTransientMessage("Collected Fresh Egg! Eat with [K] (+18 HP) or sell to Merchant.", 2.6f);
                return;
            }

            if (!isTamed)
            {
                bool usedMango = interactor.Inventory != null && interactor.Inventory.HasItem(ItemId.Mango);
                if (usedMango)
                {
                    interactor.Inventory.RemoveItemAmount(ItemId.Mango, 1);
                    CompleteTaming(cachedTracker, fedMango: true);
                    return;
                }

                tameSteps++;
                ProceduralSfx.PlayAtPoint("heal", transform.position, 0.55f);
                ProceduralVfxFactory.SpawnHealingPulse(transform.position + Vector3.up * 0.9f);
                if (tameSteps >= 2)
                {
                    CompleteTaming(cachedTracker, fedMango: false);
                }
                else
                {
                    cachedTracker?.ShowTransientMessage("Horse is calming down... Press [E] once more (or feed a Mango) to tame!", 2.6f);
                }
                return;
            }

            // Once tamed, [E] mounts & rides the Horse directly! (Boat auto-loads following horses when you board the boat)
            FirstPersonPlayerController pc = interactor.GetComponentInParent<FirstPersonPlayerController>() ?? cachedPlayer;
            if (pc != null && mountCooldown <= 0f)
            {
                MountRider(pc);
            }
        }

        private void CompleteTaming(ObjectiveTracker tracker, bool fedMango)
        {
            isTamed = true;
            isFollowing = true;
            alertTimer = 0f;
            currentHealth = maxHealth;
            EnsureRiderSeatPoint();
            UpdateSaddlebagVisual();
            CampaignStoryManager.Instance?.NotifyWildsProgress();

            ProceduralSfx.PlayAtPoint("upgrade", transform.position, 0.8f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 1.1f, new Color(0.35f, 1f, 0.65f, 0.95f));
            string how = fedMango ? "Fed Mango — " : "";
            tracker?.ShowTransientMessage(
                $"{how}Horse Tamed! Press [E]/[R] to Ride • [B]/[N] Pack Cargo • [F] Follow/Stay • Boat carries it!", 4.0f);
        }

        public void BoardBoat(IslandBoatController boat)
        {
            if (boat == null || dead || species != AnimalSpecies.Horse) return;
            if (isMounted) DismountRider();

            isOnBoat = true;
            isFollowing = true;
            boardedBoat = boat;

            Collider[] cols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) if (cols[i] != null) cols[i].enabled = false;

            // Keep horse unparented at 100% original model scale & synced in LateUpdate to the barge deck
            transform.SetParent(null, true);
            EnforceHorseRigProportions();

            Transform cargo = boat.HorseCargoPoint;
            if (cargo != null)
            {
                transform.position = cargo.position;
                transform.rotation = Quaternion.Euler(0f, cargo.eulerAngles.y, 0f);
            }
            UpdateAnimator(0f, 0f, 0.85f);
        }

        public void DisembarkBoat(Vector3 worldLandPos)
        {
            if (!isOnBoat) return;
            isOnBoat = false;
            boardedBoat = null;
            transform.SetParent(null, true);
            transform.position = worldLandPos;
            EnforceHorseRigProportions();

            Collider[] cols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) if (cols[i] != null) cols[i].enabled = true;

            homeCenter = worldLandPos;
            roamTarget = worldLandPos;
            isFollowing = true;
            UpdateAnimator(0f, 0f, 1f);
        }

        public void TakeHit(float damage, Vector3 attackerWorldPos)
        {
            if (dead || isTamed) return;
            currentHealth -= Mathf.Max(1f, damage);
            alertTimer = 5.5f;

            Vector3 away = transform.position - attackerWorldPos;
            away.y = 0f;
            if (away.sqrMagnitude > 0.001f)
            {
                away.Normalize();
                Vector3 knocked = transform.position + away * 0.45f;
                Terrain t = Terrain.activeTerrain;
                if (t != null) knocked.y = Mathf.Max(0.45f, t.SampleHeight(knocked) + t.transform.position.y);
                transform.position = knocked;
            }

            ProceduralSfx.PlayAtPoint("zombie_hit", transform.position, 0.72f);
            ProceduralVfxFactory.SpawnBloodSpray(transform.position + Vector3.up * 0.65f);

            if (currentHealth <= 0f)
            {
                Die(away);
            }
        }

        private void Die(Vector3 awayDir)
        {
            if (dead) return;
            dead = true;
            if (isMounted) DismountRider();

            ProceduralVfxFactory.SpawnArterialDeathSpray(transform.position + Vector3.up * 0.65f, awayDir == Vector3.zero ? transform.forward : awayDir);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 0.55f, new Color(0.95f, 0.72f, 0.35f, 0.95f));

            RefreshCachedRefs();
            int meat = species == AnimalSpecies.Tiger ? 4 : (species == AnimalSpecies.Horse ? 3 : 1);
            int pelts = species == AnimalSpecies.Tiger ? 3 : (species == AnimalSpecies.Horse ? 2 : 0);
            if (cachedInventory != null)
            {
                if (meat > 0) cachedInventory.AddItemAmount(ItemId.RawMeat, meat);
                if (pelts > 0) cachedInventory.AddItemAmount(ItemId.LeatherPelt, pelts);
            }

            cachedTracker?.NotifyAnimalHunted();
            string peltTxt = pelts > 0 ? $" & +{pelts} Leather Pelt" : "";
            cachedTracker?.ShowTransientMessage(
                $"Defeated {species}! Collected +{meat} Raw Meat{peltTxt}.", 3.0f);

            Collider[] cols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) if (cols[i] != null) cols[i].enabled = false;

            StartCoroutine(CollapseAndFadeRoutine());
        }

        private IEnumerator CollapseAndFadeRoutine()
        {
            Quaternion startRot = transform.rotation;
            Quaternion endRot = startRot * Quaternion.Euler(0f, 0f, 88f);
            float t = 0f;
            while (t < 0.36f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 0.36f);
                transform.rotation = Quaternion.Slerp(startRot, endRot, u * u);
                yield return null;
            }

            yield return new WaitForSeconds(3.2f);
            gameObject.SetActive(false);
        }

        private void PickRoamTarget()
        {
            roamWait = stationaryInCave ? Random.Range(0.7f, 1.8f) : Random.Range(1.2f, 3.0f);
            if (stationaryInCave)
            {
                // Prowl cleanly around the wide front cavern and cave mouth without hugging walls
                float ang = Random.Range(-Mathf.PI * 0.55f, Mathf.PI * 0.55f);
                float d = Random.Range(1.4f, 4.2f);
                Vector3 candidate = homeCenter + transform.forward * (Mathf.Cos(ang) * d * 0.65f) + transform.right * (Mathf.Sin(ang) * 2.2f);
                Terrain t = Terrain.activeTerrain;
                if (t != null) candidate.y = t.SampleHeight(candidate) + t.transform.position.y;
                roamTarget = candidate;
                return;
            }

            for (int i = 0; i < 8; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float d = Random.Range(2.5f, leashRadius * 0.75f);
                Vector3 candidate = homeCenter + new Vector3(Mathf.Cos(ang) * d, 0f, Mathf.Sin(ang) * d);
                Terrain t = Terrain.activeTerrain;
                if (t == null || (t.SampleHeight(candidate) + t.transform.position.y) >= 0.75f)
                {
                    roamTarget = candidate;
                    return;
                }
            }
            roamTarget = homeCenter;
        }

        private void EnsureRiderSeatPoint()
        {
            if (riderSeatPoint == null)
            {
                Transform existing = transform.Find("RiderSeatPoint");
                riderSeatPoint = existing != null ? existing : new GameObject("RiderSeatPoint").transform;
                if (riderSeatPoint.parent != transform) riderSeatPoint.SetParent(transform, false);
            }
            riderSeatPoint.localPosition = new Vector3(0f, 0.72f, 0.04f);
            riderSeatPoint.localRotation = Quaternion.identity;
            riderSeatPoint.localScale = Vector3.one;
        }

        private void UpdateSaddlebagVisual()
        {
            if (species != AnimalSpecies.Horse) return;
            if (saddlebagVisualRoot == null)
            {
                Transform existing = transform.Find("Horse_Saddlebags");
                if (existing != null)
                {
                    saddlebagVisualRoot = existing.gameObject;
                    saddlePackLeft = existing.Find("LeftPack");
                    saddlePackRight = existing.Find("RightPack");
                }
                else
                {
                    saddlebagVisualRoot = new GameObject("Horse_Saddlebags");
                    saddlebagVisualRoot.transform.SetParent(transform, false);

                    Material leatherMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    leatherMat.color = new Color(0.42f, 0.25f, 0.13f, 1f);
                    leatherMat.SetFloat("_Smoothness", 0.28f);

                    Material strapMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    strapMat.color = new Color(0.68f, 0.56f, 0.28f, 1f);
                    strapMat.SetFloat("_Metallic", 0.7f);

                    saddlePackLeft = CreateBagPiece("LeftPack", new Vector3(-0.34f, 1.18f, -0.18f), new Vector3(0.22f, 0.34f, 0.44f), leatherMat).transform;
                    saddlePackRight = CreateBagPiece("RightPack", new Vector3(0.34f, 1.18f, -0.18f), new Vector3(0.22f, 0.34f, 0.44f), leatherMat).transform;
                    CreateBagPiece("SaddleSeat", new Vector3(0f, 1.38f, 0.04f), new Vector3(0.48f, 0.09f, 0.52f), leatherMat);
                    CreateBagPiece("CinchStrap", new Vector3(0f, 1.16f, 0.04f), new Vector3(0.56f, 0.10f, 0.10f), strapMat);
                }
            }

            if (saddlebagVisualRoot != null)
            {
                saddlebagVisualRoot.SetActive(isTamed);
                saddlebagVisualRoot.transform.localScale = Vector3.one;
                float packScale = 1f + Mathf.Clamp01(SaddlebagCount / (float)MaxSaddlebagCapacity) * 0.24f;
                if (saddlePackLeft != null) saddlePackLeft.localScale = new Vector3(0.22f * packScale, 0.34f * packScale, 0.44f);
                if (saddlePackRight != null) saddlePackRight.localScale = new Vector3(0.22f * packScale, 0.34f * packScale, 0.44f);
            }
        }

        private GameObject CreateBagPiece(string name, Vector3 localPos, Vector3 size, Material mat)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(saddlebagVisualRoot.transform, false);
            box.transform.localPosition = localPos;
            box.transform.localScale = size;
            Collider c = box.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
            Renderer r = box.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return box;
        }

        private void BuildVisualIfNeeded()
        {
            if (visualRoot != null)
            {
                animalAnimator = visualRoot.GetComponentInChildren<Animator>(true);
                if (animalAnimator != null) animalAnimator.applyRootMotion = false;
                defaultVisualScale = visualRoot.localScale;
                if (species == AnimalSpecies.Horse) EnsureRiderSeatPoint();
                return;
            }

            Transform existing = transform.Find("AnimalVisual");
            if (existing != null)
            {
                visualRoot = existing;
                StripThirdPartyControllers(existing.gameObject);
                animalAnimator = existing.GetComponentInChildren<Animator>(true);
                if (animalAnimator != null) animalAnimator.applyRootMotion = false;
                defaultVisualScale = existing.localScale;
                if (species == AnimalSpecies.Horse) EnsureRiderSeatPoint();
                return;
            }

            BoxCollider col = GetComponent<BoxCollider>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider>();
                if (species == AnimalSpecies.Tiger)
                {
                    col.center = new Vector3(0f, 0.70f, 0f);
                    col.size = new Vector3(1.10f, 1.35f, 2.35f);
                }
                else if (species == AnimalSpecies.Horse)
                {
                    col.center = new Vector3(0f, 0.90f, 0f);
                    col.size = new Vector3(1.00f, 1.75f, 2.25f);
                }
                else
                {
                    col.center = new Vector3(0f, 0.42f, 0f);
                    col.size = new Vector3(0.68f, 0.80f, 0.78f);
                }
            }

            if (customAnimalPrefab != null)
            {
                GameObject spawned = Instantiate(customAnimalPrefab, transform, false);
                spawned.name = "AnimalVisual";
                StripThirdPartyControllers(spawned);

                float scaleFactor = species switch
                {
                    AnimalSpecies.Hen => 1.35f,
                    AnimalSpecies.Tiger => 1.15f,
                    _ => 1.0f
                };
                spawned.transform.localScale = Vector3.one * scaleFactor;
                defaultVisualScale = spawned.transform.localScale;

                animalAnimator = spawned.GetComponentInChildren<Animator>(true);
                if (animalAnimator != null) animalAnimator.applyRootMotion = false;

                SkinnedMeshRenderer[] smrs = spawned.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int i = 0; i < smrs.Length; i++) if (smrs[i] != null) smrs[i].updateWhenOffscreen = true;

                visualRoot = spawned.transform;
                if (species == AnimalSpecies.Horse) EnsureRiderSeatPoint();
                return;
            }

            GameObject fallback = new GameObject("AnimalVisual");
            fallback.transform.SetParent(transform, false);
            visualRoot = fallback.transform;
            defaultVisualScale = Vector3.one;
            if (species == AnimalSpecies.Horse) EnsureRiderSeatPoint();
        }

        private static void StripThirdPartyControllers(GameObject root)
        {
            Component[] comps = root.GetComponentsInChildren<Component>(true);
            // Pass 1: remove third-party MonoBehaviours (e.g. CreatureMover) before CharacterController they require
            for (int i = 0; i < comps.Length; i++)
            {
                Component c = comps[i];
                if (c == null) continue;
                string typeName = c.GetType().Name;
                if (typeName == "MovePlayerInput" ||
                    typeName == "CreatureMover" ||
                    typeName == "PlayerCamera" ||
                    typeName == "ThirdPersonCamera")
                {
                    if (Application.isPlaying) Destroy(c);
                    else DestroyImmediate(c);
                }
            }
            // Pass 2: remove CharacterController & leftover Colliders cleanly without dependency warnings
            for (int i = 0; i < comps.Length; i++)
            {
                Component c = comps[i];
                if (c == null) continue;
                string typeName = c.GetType().Name;
                if (typeName == "CharacterController" || c is Collider)
                {
                    if (Application.isPlaying) Destroy(c);
                    else DestroyImmediate(c);
                }
            }
        }

        private static IslandBoatController FindNearbyBoat(Vector3 origin, float radius)
        {
            IslandBoatController[] boats = FindObjectsByType<IslandBoatController>();
            IslandBoatController best = null;
            float bestSq = radius * radius;
            for (int i = 0; i < boats.Length; i++)
            {
                if (boats[i] == null) continue;
                float sq = (boats[i].transform.position - origin).sqrMagnitude;
                if (sq <= bestSq)
                {
                    bestSq = sq;
                    best = boats[i];
                }
            }
            return best;
        }

        private static Vector2 ReadMoveInput()
        {
            float x = 0f;
            float y = 0f;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) y += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) y -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) x += 1f;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) x -= 1f;
            }
#endif
            if (Mathf.Abs(x) < 0.01f) x = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(y) < 0.01f) y = Input.GetAxisRaw("Vertical");
            return new Vector2(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(y, -1f, 1f));
        }

        private static bool ReadSprintHeld()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed))
            {
                return true;
            }
#endif
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        }

        private static bool ReadJumpPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) return true;
#endif
            return Input.GetKeyDown(KeyCode.Space);
        }

        private static bool ReadKeyPressed(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (key == KeyCode.E && Keyboard.current.eKey.wasPressedThisFrame) return true;
                if (key == KeyCode.R && Keyboard.current.rKey.wasPressedThisFrame) return true;
                if (key == KeyCode.F && Keyboard.current.fKey.wasPressedThisFrame) return true;
                if (key == KeyCode.B && Keyboard.current.bKey.wasPressedThisFrame) return true;
                if (key == KeyCode.N && Keyboard.current.nKey.wasPressedThisFrame) return true;
            }
#endif
            return Input.GetKeyDown(key);
        }
    }
}
