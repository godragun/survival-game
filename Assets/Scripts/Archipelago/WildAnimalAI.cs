using System.Collections;
using UnityEngine;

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
    /// - All wild animals fight back when provoked (and the Cave Tiger guards its cave).
    /// - Horses can be tamed ([E] or Mango), follow the player, and board/ride on the Boat!
    /// </summary>
    public class WildAnimalAI : MonoBehaviour, IInteractable
    {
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
        private int tameSteps;
        private Vector3 homeCenter;
        private Vector3 roamTarget;
        private float roamWait;
        private float alertTimer;
        private float attackCooldown;
        private Transform visualRoot;
        private Animator animalAnimator;
        private Vector3 defaultVisualScale = Vector3.one;
        private IslandBoatController boardedBoat;
        private float animVert;
        private float animState;

        public AnimalSpecies Species => species;
        public bool IsDead => dead;
        public bool IsTamed => isTamed;
        public bool IsFollowing => isFollowing;
        public bool IsOnBoat => isOnBoat;

        public string InteractionPrompt
        {
            get
            {
                if (dead || species != AnimalSpecies.Horse || isOnBoat) return string.Empty;
                if (!isTamed)
                {
                    InventorySystem inv = FindAnyObjectByType<InventorySystem>();
                    if (inv != null && inv.HasItem(ItemId.Mango))
                    {
                        return "Tame Wild Horse with Mango [E]";
                    }
                    return $"Calm & Tame Wild Horse [E] ({tameSteps}/2)";
                }

                IslandBoatController boat = FindNearbyBoat(transform.position, 10.5f);
                if (boat != null && !boat.HasCarriedHorse)
                {
                    return "Load Tamed Horse onto Boat [E]";
                }

                return isFollowing
                    ? "Tamed Horse (Following) — Command Stay [E]"
                    : "Tamed Horse (Waiting) — Command Follow [E]";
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
        }

        private void ApplySpeciesStats()
        {
            switch (species)
            {
                case AnimalSpecies.Tiger:
                    maxHealth = 140f;
                    patrolSpeed = 2.2f;
                    chargeSpeed = 5.8f;
                    attackDamage = 18f;
                    break;
                case AnimalSpecies.Horse:
                    maxHealth = 95f;
                    patrolSpeed = 2.1f;
                    chargeSpeed = 5.8f;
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

        private void Update()
        {
            if (dead) return;

            if (attackCooldown > 0f) attackCooldown -= Time.deltaTime;
            if (alertTimer > 0f) alertTimer -= Time.deltaTime;

            if (isOnBoat)
            {
                if (boardedBoat != null)
                {
                    Transform cargo = boardedBoat.HorseCargoPoint;
                    if (cargo != null)
                    {
                        transform.position = cargo.position;
                        transform.rotation = cargo.rotation;
                    }
                }
                UpdateAnimator(0f, 0f);
                return;
            }

            FirstPersonPlayerController player = FindAnyObjectByType<FirstPersonPlayerController>();
            float distToPlayer = player != null
                ? Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(player.transform.position.x, player.transform.position.z))
                : 999f;

            // Tamed Horse behavior: follow player cleanly on foot
            if (species == AnimalSpecies.Horse && isTamed)
            {
                if (isFollowing && player != null && !player.IsInBoat)
                {
                    Vector3 toPlayer = player.transform.position - transform.position;
                    toPlayer.y = 0f;
                    float d = toPlayer.magnitude;
                    if (d > 3.2f)
                    {
                        float followSpeed = d > 7.5f ? chargeSpeed : patrolSpeed * 1.35f;
                        MoveOnTerrain(toPlayer.normalized, followSpeed, runAnim: d > 7.5f);
                        return;
                    }
                }
                UpdateAnimator(0f, 0f);
                return;
            }

            // Cave Tiger stays in its cave unless player approaches cave mouth or attacks it
            if (species == AnimalSpecies.Tiger && stationaryInCave)
            {
                bool playerInCaveZone = player != null && !player.IsInBoat && distToPlayer <= 8.5f;
                if (playerInCaveZone || alertTimer > 0f)
                {
                    if (player != null)
                    {
                        Vector3 toPlayer = player.transform.position - transform.position;
                        toPlayer.y = 0f;
                        float d = toPlayer.magnitude;
                        float distFromCave = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(homeCenter.x, homeCenter.z));
                        if (d > 1.95f && distFromCave < leashRadius)
                        {
                            MoveOnTerrain(toPlayer.normalized, chargeSpeed * 0.85f, runAnim: true);
                        }
                        else
                        {
                            if (toPlayer.sqrMagnitude > 0.01f)
                            {
                                Quaternion look = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                                transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 7f);
                            }
                            UpdateAnimator(0f, 0f);
                            if (d <= 2.35f && attackCooldown <= 0f)
                            {
                                AttackPlayer(player, "Mauled by the Cave Tiger!");
                            }
                        }
                        return;
                    }
                }

                // Return to cave center if drifted slightly, otherwise rest calmly inside cave
                Vector3 toHome = homeCenter - transform.position;
                toHome.y = 0f;
                if (toHome.magnitude > 0.8f)
                {
                    MoveOnTerrain(toHome.normalized, patrolSpeed, runAnim: false);
                }
                else
                {
                    if (player != null && distToPlayer < 14f)
                    {
                        Vector3 face = player.transform.position - transform.position;
                        face.y = 0f;
                        if (face.sqrMagnitude > 0.01f)
                        {
                            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face.normalized), Time.deltaTime * 3.5f);
                        }
                    }
                    UpdateAnimator(0f, 0f);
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
                    MoveOnTerrain(toPlayer.normalized, chargeSpeed, runAnim: true);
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
                MoveOnTerrain(toTarget.normalized, patrolSpeed, runAnim: false);
            }
        }

        private void AttackPlayer(FirstPersonPlayerController player, string deathBanner)
        {
            attackCooldown = species == AnimalSpecies.Hen ? 1.25f : 1.55f;
            PlayerHealth hp = player.GetComponent<PlayerHealth>();
            hp?.TakeDamage(attackDamage, transform.position, deathBanner);
            ProceduralSfx.PlayAtPoint("zombie_hit", transform.position, species == AnimalSpecies.Hen ? 0.38f : 0.68f);
        }

        private void MoveOnTerrain(Vector3 moveDir, float speed, bool runAnim)
        {
            if (moveDir.sqrMagnitude < 0.001f)
            {
                UpdateAnimator(0f, 0f);
                return;
            }

            Vector3 next = transform.position + moveDir * (speed * Time.deltaTime);
            Terrain t = Terrain.activeTerrain;
            if (t != null)
            {
                float groundY = t.SampleHeight(next) + t.transform.position.y;
                if (groundY >= 0.45f)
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

            Quaternion look = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 6.5f);
            UpdateAnimator(1f, runAnim ? 1f : 0f);
        }

        private void UpdateAnimator(float targetVert, float targetState)
        {
            if (animalAnimator == null) return;
            animVert = Mathf.MoveTowards(animVert, targetVert, Time.deltaTime * 5f);
            animState = Mathf.MoveTowards(animState, targetState, Time.deltaTime * 5f);
            animalAnimator.SetFloat("Vert", animVert);
            animalAnimator.SetFloat("State", animState);
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return !dead && species == AnimalSpecies.Horse && !isOnBoat && interactor != null;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;

            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();

            if (!isTamed)
            {
                bool usedMango = interactor.Inventory != null && interactor.Inventory.HasItem(ItemId.Mango);
                if (usedMango)
                {
                    interactor.Inventory.RemoveItemAmount(ItemId.Mango, 1);
                    CompleteTaming(tracker, fedMango: true);
                    return;
                }

                tameSteps++;
                ProceduralSfx.PlayAtPoint("heal", transform.position, 0.55f);
                ProceduralVfxFactory.SpawnHealingPulse(transform.position + Vector3.up * 0.9f);
                if (tameSteps >= 2)
                {
                    CompleteTaming(tracker, fedMango: false);
                }
                else
                {
                    tracker?.ShowTransientMessage("Horse is calming down... Press [E] once more (or feed a Mango) to tame!", 2.6f);
                }
                return;
            }

            IslandBoatController boat = FindNearbyBoat(transform.position, 10.5f);
            if (boat != null && !boat.HasCarriedHorse)
            {
                boat.TryLoadHorse(this);
                return;
            }

            isFollowing = !isFollowing;
            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.45f);
            tracker?.ShowTransientMessage(
                isFollowing
                    ? "Tamed Horse is now following you! Walk near your Boat to carry it aboard."
                    : "Tamed Horse will wait here.", 2.6f);
        }

        private void CompleteTaming(ObjectiveTracker tracker, bool fedMango)
        {
            isTamed = true;
            isFollowing = true;
            alertTimer = 0f;
            currentHealth = maxHealth;

            ProceduralSfx.PlayAtPoint("upgrade", transform.position, 0.8f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 1.1f, new Color(0.35f, 1f, 0.65f, 0.95f));
            string how = fedMango ? "Fed Mango — " : "";
            tracker?.ShowTransientMessage(
                $"{how}Horse Tamed! It will follow you — board your Boat nearby to carry it across islands!", 3.6f);
        }

        public void BoardBoat(IslandBoatController boat)
        {
            if (boat == null || dead || species != AnimalSpecies.Horse) return;
            isOnBoat = true;
            isFollowing = true;
            boardedBoat = boat;

            Collider[] cols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) if (cols[i] != null) cols[i].enabled = false;

            if (visualRoot != null)
            {
                visualRoot.localScale = defaultVisualScale * 0.68f;
            }

            Transform cargo = boat.HorseCargoPoint;
            transform.SetParent(cargo != null ? cargo : boat.transform, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            UpdateAnimator(0f, 0f);
        }

        public void DisembarkBoat(Vector3 worldLandPos)
        {
            if (!isOnBoat) return;
            isOnBoat = false;
            boardedBoat = null;
            transform.SetParent(null, true);
            transform.position = worldLandPos;

            Collider[] cols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) if (cols[i] != null) cols[i].enabled = true;

            if (visualRoot != null)
            {
                visualRoot.localScale = defaultVisualScale;
            }

            homeCenter = worldLandPos;
            roamTarget = worldLandPos;
            isFollowing = true;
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
                Vector3 knocked = transform.position + away * 0.55f;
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

            ProceduralVfxFactory.SpawnArterialDeathSpray(transform.position + Vector3.up * 0.65f, awayDir == Vector3.zero ? transform.forward : awayDir);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 0.55f, new Color(0.95f, 0.72f, 0.35f, 0.95f));

            InventorySystem inv = FindAnyObjectByType<InventorySystem>();
            int meat = species == AnimalSpecies.Tiger ? 4 : (species == AnimalSpecies.Horse ? 3 : 1);
            int pelts = species == AnimalSpecies.Tiger ? 3 : (species == AnimalSpecies.Horse ? 2 : 0);
            if (inv != null)
            {
                if (meat > 0) inv.AddItemAmount(ItemId.RawMeat, meat);
                if (pelts > 0) inv.AddItemAmount(ItemId.LeatherPelt, pelts);
            }

            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            tracker?.NotifyAnimalHunted();
            string peltTxt = pelts > 0 ? $" & +{pelts} Leather Pelt" : "";
            tracker?.ShowTransientMessage(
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
            roamWait = Random.Range(1.2f, 3.0f);
            if (stationaryInCave)
            {
                roamTarget = homeCenter;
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

        private void BuildVisualIfNeeded()
        {
            if (visualRoot != null)
            {
                animalAnimator = visualRoot.GetComponentInChildren<Animator>(true);
                if (animalAnimator != null) animalAnimator.applyRootMotion = false;
                defaultVisualScale = visualRoot.localScale;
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
                return;
            }

            GameObject fallback = new GameObject("AnimalVisual");
            fallback.transform.SetParent(transform, false);
            visualRoot = fallback.transform;
            defaultVisualScale = Vector3.one;
        }

        private static void StripThirdPartyControllers(GameObject root)
        {
            Component[] comps = root.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < comps.Length; i++)
            {
                Component c = comps[i];
                if (c == null) continue;
                string typeName = c.GetType().Name;
                if (typeName == "MovePlayerInput" ||
                    typeName == "CreatureMover" ||
                    typeName == "PlayerCamera" ||
                    typeName == "ThirdPersonCamera" ||
                    typeName == "CharacterController" ||
                    c is Collider)
                {
                    if (Application.isPlaying) Destroy(c);
                    else DestroyImmediate(c);
                }
            }
        }

        private static IslandBoatController FindNearbyBoat(Vector3 origin, float radius)
        {
            IslandBoatController[] boats = FindObjectsByType<IslandBoatController>(FindObjectsSortMode.None);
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
    }
}
