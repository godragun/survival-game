using System.Collections;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Zone-bound terrain-grounded Infected/Zombie enemy.
    /// Patrols a designated quarantine pocket, aggros nearby players, telegraphs melee strikes,
    /// reacts cleanly to Survival Sword hits/throws, and drops healing/wood loot on defeat.
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public class ZombieEnemy : MonoBehaviour
    {
        [Header("Combat")]
        [SerializeField] private float maxHealth = 90f;
        [SerializeField] private float attackDamage = 18f;
        [SerializeField] private float attackRange = 2.15f;
        [SerializeField] private float attackCooldown = 1.35f;
        [SerializeField] private float windupSeconds = 0.32f;

        [Header("Zone Leash & Movement")]
        [SerializeField] private Vector3 zoneCenter;
        [SerializeField] private float zoneRadius = 22f;
        [SerializeField] private float aggroRadius = 15f;
        [SerializeField] private float patrolRadius = 6f;
        [SerializeField] private float patrolSpeed = 1.85f;
        [SerializeField] private float chaseSpeed = 4.15f;

        [Header("Loot Drop")]
        [SerializeField] private ItemId dropItem = ItemId.Medkit;

        private Transform visualRoot;
        private Transform leftArmPivot;
        private Transform rightArmPivot;
        private Transform headPivot;
        private Renderer[] bodyRenderers;
        private MaterialPropertyBlock propertyBlock;

        private float currentHealth;
        private bool dead;
        private bool aggroed;
        private bool windingUp;
        private float attackCooldownTimer;
        private float flashTimer;
        private Vector3 spawnAnchor;
        private Vector3 patrolTarget;
        private float patrolPauseTimer;
        private Transform targetPlayer;

        public bool IsDead => dead;

        public void ConfigureZone(Vector3 homePos, Vector3 center, float zoneRad, float aggroRad = 15f, ItemId lootDrop = ItemId.Medkit)
        {
            spawnAnchor = homePos;
            zoneCenter = center;
            zoneRadius = Mathf.Max(8f, zoneRad);
            aggroRadius = Mathf.Clamp(aggroRad, 6f, zoneRadius + 2f);
            dropItem = lootDrop;
        }

        private void Awake()
        {
            currentHealth = maxHealth;
            spawnAnchor = transform.position;
            if (zoneCenter == Vector3.zero) zoneCenter = spawnAnchor;

            CapsuleCollider col = GetComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.95f, 0f);
            col.radius = 0.45f;
            col.height = 1.9f;
            col.isTrigger = false;

            Transform existingVisual = transform.Find("ZombieVisual");
            if (existingVisual == null)
            {
                GameObject vis = new GameObject("ZombieVisual");
                vis.transform.SetParent(transform, false);
                visualRoot = vis.transform;
                ZombieMeshFactory.BuildVisual(visualRoot, out leftArmPivot, out rightArmPivot, out headPivot);
            }
            else
            {
                visualRoot = existingVisual;
                leftArmPivot = visualRoot.Find("ArmPivot_L");
                rightArmPivot = visualRoot.Find("ArmPivot_R");
                headPivot = visualRoot.Find("HeadPivot");
            }

            bodyRenderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            propertyBlock = new MaterialPropertyBlock();
            PickNextPatrolPoint();
        }

        private void Update()
        {
            if (dead) return;

            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsGameplayInputAllowed)
            {
                return;
            }

            if (attackCooldownTimer > 0f)
            {
                attackCooldownTimer -= Time.deltaTime;
            }

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f)
                {
                    ApplyHitFlash(0f);
                }
            }

            if (targetPlayer == null)
            {
                FirstPersonPlayerController pc = FindAnyObjectByType<FirstPersonPlayerController>();
                if (pc != null) targetPlayer = pc.transform;
            }

            bool shouldChase = false;
            float playerDist = float.MaxValue;
            if (targetPlayer != null)
            {
                playerDist = HorizontalDistance(transform.position, targetPlayer.position);
                float playerDistFromZone = HorizontalDistance(zoneCenter, targetPlayer.position);
                bool playerInZone = playerDistFromZone <= zoneRadius + 2.5f;

                if (playerInZone && playerDist <= aggroRadius)
                {
                    if (!aggroed)
                    {
                        aggroed = true;
                        ProceduralSfx.PlayAtPoint("zombie_groan", transform.position + Vector3.up * 1.4f, 0.55f);
                    }

                    shouldChase = true;
                }
                else if (aggroed && playerInZone && playerDist <= aggroRadius + 6f)
                {
                    shouldChase = true;
                }
                else
                {
                    aggroed = false;
                }
            }

            if (shouldChase && targetPlayer != null && !windingUp)
            {
                FaceTarget(targetPlayer.position);

                if (playerDist <= attackRange)
                {
                    if (attackCooldownTimer <= 0f)
                    {
                        StartCoroutine(AttackRoutine());
                    }
                }
                else
                {
                    MoveToward(targetPlayer.position, chaseSpeed);
                    AnimateWalk(chaseSpeed);
                }
            }
            else if (!windingUp)
            {
                UpdatePatrol();
            }

            SnapToGround();
        }

        private void UpdatePatrol()
        {
            if (patrolPauseTimer > 0f)
            {
                patrolPauseTimer -= Time.deltaTime;
                AnimateIdle();
                return;
            }

            float dist = HorizontalDistance(transform.position, patrolTarget);
            if (dist < 0.7f)
            {
                patrolPauseTimer = Random.Range(1.0f, 2.4f);
                PickNextPatrolPoint();
                return;
            }

            FaceTarget(patrolTarget);
            MoveToward(patrolTarget, patrolSpeed);
            AnimateWalk(patrolSpeed * 0.7f);
        }

        private void PickNextPatrolPoint()
        {
            Vector2 rnd = Random.insideUnitCircle * patrolRadius;
            Vector3 candidate = spawnAnchor + new Vector3(rnd.x, 0f, rnd.y);
            Vector3 fromCenter = candidate - zoneCenter;
            fromCenter.y = 0f;
            if (fromCenter.magnitude > zoneRadius - 1.5f)
            {
                candidate = zoneCenter + fromCenter.normalized * (zoneRadius - 1.5f);
            }

            patrolTarget = candidate;
        }

        private void MoveToward(Vector3 worldTarget, float speed)
        {
            Vector3 dir = worldTarget - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;

            Vector3 next = transform.position + dir.normalized * (speed * Time.deltaTime);

            // Prevent wading into deep ocean water
            float groundY = SampleGroundHeight(next);
            if (groundY < 0.18f)
            {
                PickNextPatrolPoint();
                return;
            }

            next.y = groundY;
            transform.position = next;
        }

        private void SnapToGround()
        {
            float y = SampleGroundHeight(transform.position);
            Vector3 p = transform.position;
            p.y = y;
            transform.position = p;
        }

        private static float SampleGroundHeight(Vector3 pos)
        {
            Terrain t = Terrain.activeTerrain;
            if (t != null)
            {
                return t.SampleHeight(pos) + t.transform.position.y;
            }

            if (Physics.Raycast(pos + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 16f))
            {
                return hit.point.y;
            }

            return pos.y;
        }

        private void FaceTarget(Vector3 worldPos)
        {
            Vector3 dir = worldPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 8f);
            }
        }

        private IEnumerator AttackRoutine()
        {
            windingUp = true;
            attackCooldownTimer = attackCooldown;

            // Telegraph raise arms
            float elapsed = 0f;
            while (elapsed < windupSeconds && !dead)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / windupSeconds);
                if (leftArmPivot != null) leftArmPivot.localRotation = Quaternion.Euler(-70f - 45f * t, 4f, -6f);
                if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Euler(-74f - 45f * t, -4f, 6f);
                yield return null;
            }

            if (!dead && targetPlayer != null)
            {
                float dist = HorizontalDistance(transform.position, targetPlayer.position);
                if (dist <= attackRange + 0.55f)
                {
                    PlayerHealth health = targetPlayer.GetComponent<PlayerHealth>() ?? targetPlayer.GetComponentInParent<PlayerHealth>();
                    health?.TakeDamage(attackDamage, transform.position, "Overrun by the Infected in the Quarantine Zone!");
                }
            }

            if (leftArmPivot != null) leftArmPivot.localRotation = Quaternion.Euler(-68f, 4f, -6f);
            if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Euler(-74f, -4f, 6f);
            windingUp = false;
        }

        public void TakeHit(float damage, Vector3 attackerWorldPos)
        {
            if (dead) return;

            currentHealth -= Mathf.Max(1f, damage);
            aggroed = true;
            flashTimer = 0.2f;
            ApplyHitFlash(1f);
            ProceduralSfx.PlayAtPoint("zombie_hit", transform.position + Vector3.up * 1.2f, 0.8f);

            // Knockback away from sword strike
            Vector3 away = transform.position - attackerWorldPos;
            away.y = 0f;
            if (away.sqrMagnitude > 0.001f)
            {
                Vector3 pushed = transform.position + away.normalized * 0.75f;
                float groundY = SampleGroundHeight(pushed);
                if (groundY >= 0.1f)
                {
                    pushed.y = groundY;
                    transform.position = pushed;
                }
            }

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            dead = true;
            StopAllCoroutines();

            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            FindAnyObjectByType<ObjectiveTracker>()?.NotifyZombieDefeated();
            SpawnLootDrop();
            StartCoroutine(DeathFallRoutine());
        }

        private void SpawnLootDrop()
        {
            if (dropItem == ItemId.None) return;

            GameObject drop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            drop.name = $"Drop_{dropItem}";
            drop.transform.position = transform.position + Vector3.up * 0.5f;
            drop.transform.localScale = dropItem == ItemId.Medkit
                ? new Vector3(0.42f, 0.28f, 0.34f)
                : new Vector3(0.38f, 0.22f, 0.22f);

            Renderer r = drop.GetComponent<Renderer>();
            if (r != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material m = new Material(sh);
                Color col = dropItem == ItemId.Medkit ? new Color(0.95f, 0.24f, 0.24f) : new Color(0.58f, 0.38f, 0.18f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                if (m.HasProperty("_Color")) m.SetColor("_Color", col);
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", col * 0.65f);
                }

                r.sharedMaterial = m;
            }

            CollectibleItem item = drop.AddComponent<CollectibleItem>();
            item.Configure(dropItem);
        }

        private IEnumerator DeathFallRoutine()
        {
            Quaternion start = transform.rotation;
            Quaternion end = start * Quaternion.Euler(85f, 0f, 15f);
            float t = 0f;
            while (t < 0.55f)
            {
                t += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(start, end, Mathf.Clamp01(t / 0.55f));
                yield return null;
            }

            yield return new WaitForSeconds(2.5f);
            Destroy(gameObject);
        }

        private void AnimateWalk(float speedFactor)
        {
            float sway = Mathf.Sin(Time.time * (3.2f + speedFactor)) * 8f;
            if (leftArmPivot != null) leftArmPivot.localRotation = Quaternion.Euler(-68f + sway, 4f, -6f);
            if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Euler(-74f - sway, -4f, 6f);
            if (headPivot != null) headPivot.localRotation = Quaternion.Euler(0f, 0f, sway * 0.45f);
        }

        private void AnimateIdle()
        {
            float breath = Mathf.Sin(Time.time * 1.8f) * 3.5f;
            if (headPivot != null) headPivot.localRotation = Quaternion.Euler(breath, 0f, 0f);
        }

        private void ApplyHitFlash(float amount)
        {
            if (bodyRenderers == null || propertyBlock == null) return;
            Color flash = Color.Lerp(Color.black, new Color(0.95f, 0.15f, 0.1f) * 2.2f, amount);
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                Renderer r = bodyRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_EmissionColor", flash);
                r.SetPropertyBlock(propertyBlock);
            }
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
