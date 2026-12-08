using System.Collections;
using UnityEngine;

namespace Gamora.LastSignal
{
    public enum AnimalSpecies
    {
        WildBoar = 0,
        IslandDeer = 1
    }

    /// <summary>
    /// Huntable island wildlife (Boar / Deer) for Wilds Hunting Island.
    /// Supports Asset Store animal prefab overrides or clean offline URP 3D models.
    /// Drops Raw Meat & Leather Pelts on defeat with blood VFX & collapse physics.
    /// </summary>
    public class WildAnimalAI : MonoBehaviour
    {
        [Header("Species & Stats")]
        [SerializeField] private AnimalSpecies species = AnimalSpecies.WildBoar;
        [SerializeField] private float maxHealth = 60f;
        [SerializeField] private float patrolSpeed = 2.0f;
        [SerializeField] private float fleeOrChargeSpeed = 5.4f;
        [SerializeField] private float leashRadius = 18f;
        [SerializeField] private float boarAttackDamage = 10f;
        [SerializeField] private GameObject customAnimalPrefab;

        private float currentHealth;
        private bool dead;
        private Vector3 homeCenter;
        private Vector3 roamTarget;
        private float roamWait;
        private float alertTimer;
        private float attackCooldown;
        private Transform visualRoot;
        private Transform[] legs;
        private float walkCycle;

        public bool IsDead => dead;

        public void Configure(AnimalSpecies kind, Vector3 zoneCenter, float zoneRad, GameObject optionalPrefab = null)
        {
            species = kind;
            homeCenter = zoneCenter;
            leashRadius = Mathf.Max(8f, zoneRad);
            customAnimalPrefab = optionalPrefab;
            maxHealth = species == AnimalSpecies.WildBoar ? 75f : 52f;
            currentHealth = maxHealth;
            BuildVisualIfNeeded();
        }

        private void Awake()
        {
            if (homeCenter == Vector3.zero) homeCenter = transform.position;
            maxHealth = species == AnimalSpecies.WildBoar ? 75f : 52f;
            currentHealth = maxHealth;
            BuildVisualIfNeeded();
            PickRoamTarget();
        }

        private void Update()
        {
            if (dead) return;

            if (attackCooldown > 0f) attackCooldown -= Time.deltaTime;
            if (alertTimer > 0f) alertTimer -= Time.deltaTime;

            FirstPersonPlayerController player = FindAnyObjectByType<FirstPersonPlayerController>();
            float distToPlayer = player != null
                ? Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(player.transform.position.x, player.transform.position.z))
                : 999f;

            // Deer flee smoothly if approached; Boars get defensive when hurt
            if (species == AnimalSpecies.IslandDeer && player != null && distToPlayer < 7.5f)
            {
                alertTimer = Mathf.Max(alertTimer, 2.5f);
            }

            Vector3 moveDir = Vector3.zero;
            float speed = patrolSpeed;

            if (alertTimer > 0f && player != null)
            {
                if (species == AnimalSpecies.WildBoar)
                {
                    // Boar charges within island leash
                    Vector3 toPlayer = player.transform.position - transform.position;
                    toPlayer.y = 0f;
                    float distFromHome = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(homeCenter.x, homeCenter.z));
                    if (distFromHome < leashRadius && toPlayer.magnitude > 1.45f)
                    {
                        moveDir = toPlayer.normalized;
                        speed = fleeOrChargeSpeed * 0.9f;
                    }
                    else if (toPlayer.magnitude <= 1.65f && attackCooldown <= 0f)
                    {
                        attackCooldown = 1.6f;
                        PlayerHealth hp = player.GetComponent<PlayerHealth>();
                        hp?.TakeDamage(boarAttackDamage, transform.position, "Defeated by a charging Wild Boar!");
                        ProceduralSfx.PlayAtPoint("zombie_hit", transform.position, 0.55f);
                    }
                }
                else
                {
                    // Deer bolts away inside leash radius
                    Vector3 away = transform.position - player.transform.position;
                    away.y = 0f;
                    if (away.sqrMagnitude > 0.01f)
                    {
                        Vector3 desired = transform.position + away.normalized * 4f;
                        if (Vector2.Distance(new Vector2(desired.x, desired.z), new Vector2(homeCenter.x, homeCenter.z)) < leashRadius)
                        {
                            moveDir = away.normalized;
                            speed = fleeOrChargeSpeed;
                        }
                        else
                        {
                            PickRoamTarget();
                            moveDir = (roamTarget - transform.position);
                            moveDir.y = 0f;
                            if (moveDir.sqrMagnitude > 0.1f) moveDir.Normalize();
                            speed = fleeOrChargeSpeed * 0.85f;
                        }
                    }
                }
            }
            else
            {
                Vector3 toTarget = roamTarget - transform.position;
                toTarget.y = 0f;
                if (toTarget.magnitude < 0.9f)
                {
                    roamWait -= Time.deltaTime;
                    if (roamWait <= 0f) PickRoamTarget();
                }
                else
                {
                    moveDir = toTarget.normalized;
                }
            }

            if (moveDir.sqrMagnitude > 0.001f)
            {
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
                    }
                }
                else
                {
                    transform.position = next;
                }

                Quaternion look = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 6.5f);
                AnimateWalk(speed);
            }
        }

        public void TakeHit(float damage, Vector3 attackerWorldPos)
        {
            if (dead) return;
            currentHealth -= Mathf.Max(1f, damage);
            alertTimer = 4.5f;

            Vector3 away = transform.position - attackerWorldPos;
            away.y = 0f;
            if (away.sqrMagnitude > 0.001f)
            {
                away.Normalize();
                Vector3 knocked = transform.position + away * 0.65f;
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
            int meat = species == AnimalSpecies.WildBoar ? 2 : 2;
            int pelts = species == AnimalSpecies.IslandDeer ? 2 : 1;
            if (inv != null)
            {
                inv.AddItemAmount(ItemId.RawMeat, meat);
                inv.AddItemAmount(ItemId.LeatherPelt, pelts);
            }

            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            tracker?.NotifyAnimalHunted();
            tracker?.ShowTransientMessage(
                $"Hunted {species}! Collected +{meat} Raw Meat & +{pelts} Leather Pelt (Cook or Sell!).", 3.0f);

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
            roamWait = Random.Range(1.0f, 2.8f);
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

        private void AnimateWalk(float speed)
        {
            if (legs == null || legs.Length == 0) return;
            walkCycle += Time.deltaTime * speed * 3.8f;
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                float swing = Mathf.Sin(walkCycle + (i % 2 == 0 ? 0f : Mathf.PI)) * 22f;
                legs[i].localRotation = Quaternion.Euler(swing, 0f, 0f);
            }
        }

        private void BuildVisualIfNeeded()
        {
            if (visualRoot != null) return;
            Transform existing = transform.Find("AnimalVisual");
            if (existing != null)
            {
                visualRoot = existing;
                return;
            }

            BoxCollider col = GetComponent<BoxCollider>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.55f, 0f);
                col.size = species == AnimalSpecies.WildBoar
                    ? new Vector3(0.85f, 0.85f, 1.25f)
                    : new Vector3(0.75f, 1.20f, 1.35f);
            }

            if (customAnimalPrefab != null)
            {
                GameObject spawned = Instantiate(customAnimalPrefab, transform, false);
                spawned.name = "AnimalVisual";
                visualRoot = spawned.transform;
                return;
            }

            GameObject root = new GameObject("AnimalVisual");
            root.transform.SetParent(transform, false);
            visualRoot = root.transform;

            if (species == AnimalSpecies.WildBoar)
            {
                Material hide = MakeMat(new Color(0.36f, 0.24f, 0.16f));
                Material snout = MakeMat(new Color(0.62f, 0.42f, 0.36f));
                Material tusk = MakeMat(new Color(0.95f, 0.92f, 0.82f));
                MakePart(PrimitiveType.Capsule, root.transform, "Body", new Vector3(0f, 0.52f, 0f), new Vector3(0.62f, 0.58f, 0.95f), Quaternion.Euler(90f, 0f, 0f), hide);
                MakePart(PrimitiveType.Sphere, root.transform, "Head", new Vector3(0f, 0.54f, 0.52f), new Vector3(0.42f, 0.40f, 0.44f), Quaternion.identity, hide);
                MakePart(PrimitiveType.Cylinder, root.transform, "Snout", new Vector3(0f, 0.48f, 0.76f), new Vector3(0.20f, 0.08f, 0.20f), Quaternion.Euler(90f, 0f, 0f), snout);
                MakePart(PrimitiveType.Cube, root.transform, "TuskL", new Vector3(-0.12f, 0.50f, 0.76f), new Vector3(0.04f, 0.14f, 0.04f), Quaternion.Euler(35f, 0f, 12f), tusk);
                MakePart(PrimitiveType.Cube, root.transform, "TuskR", new Vector3(0.12f, 0.50f, 0.76f), new Vector3(0.04f, 0.14f, 0.04f), Quaternion.Euler(35f, 0f, -12f), tusk);

                legs = new[]
                {
                    MakePart(PrimitiveType.Cylinder, root.transform, "LegFL", new Vector3(-0.18f, 0.24f, 0.30f), new Vector3(0.12f, 0.24f, 0.12f), Quaternion.identity, hide).transform,
                    MakePart(PrimitiveType.Cylinder, root.transform, "LegFR", new Vector3(0.18f, 0.24f, 0.30f), new Vector3(0.12f, 0.24f, 0.12f), Quaternion.identity, hide).transform,
                    MakePart(PrimitiveType.Cylinder, root.transform, "LegBL", new Vector3(-0.18f, 0.24f, -0.30f), new Vector3(0.12f, 0.24f, 0.12f), Quaternion.identity, hide).transform,
                    MakePart(PrimitiveType.Cylinder, root.transform, "LegBR", new Vector3(0.18f, 0.24f, -0.30f), new Vector3(0.12f, 0.24f, 0.12f), Quaternion.identity, hide).transform
                };
            }
            else
            {
                Material coat = MakeMat(new Color(0.64f, 0.44f, 0.24f));
                Material antler = MakeMat(new Color(0.84f, 0.78f, 0.66f));
                MakePart(PrimitiveType.Capsule, root.transform, "Body", new Vector3(0f, 0.78f, 0f), new Vector3(0.46f, 0.62f, 0.46f), Quaternion.Euler(90f, 0f, 0f), coat);
                MakePart(PrimitiveType.Cylinder, root.transform, "Neck", new Vector3(0f, 1.05f, 0.42f), new Vector3(0.18f, 0.28f, 0.18f), Quaternion.Euler(24f, 0f, 0f), coat);
                MakePart(PrimitiveType.Sphere, root.transform, "Head", new Vector3(0f, 1.28f, 0.54f), new Vector3(0.28f, 0.26f, 0.38f), Quaternion.identity, coat);
                MakePart(PrimitiveType.Cube, root.transform, "AntlerL", new Vector3(-0.12f, 1.48f, 0.50f), new Vector3(0.04f, 0.26f, 0.04f), Quaternion.Euler(-15f, 0f, 22f), antler);
                MakePart(PrimitiveType.Cube, root.transform, "AntlerR", new Vector3(0.12f, 1.48f, 0.50f), new Vector3(0.04f, 0.26f, 0.04f), Quaternion.Euler(-15f, 0f, -22f), antler);

                legs = new[]
                {
                    MakePart(PrimitiveType.Cylinder, root.transform, "LegFL", new Vector3(-0.14f, 0.36f, 0.36f), new Vector3(0.09f, 0.36f, 0.09f), Quaternion.identity, coat).transform,
                    MakePart(PrimitiveType.Cylinder, root.transform, "LegFR", new Vector3(0.14f, 0.36f, 0.36f), new Vector3(0.09f, 0.36f, 0.09f), Quaternion.identity, coat).transform,
                    MakePart(PrimitiveType.Cylinder, root.transform, "LegBL", new Vector3(-0.14f, 0.36f, -0.36f), new Vector3(0.09f, 0.36f, 0.09f), Quaternion.identity, coat).transform,
                    MakePart(PrimitiveType.Cylinder, root.transform, "LegBR", new Vector3(0.14f, 0.36f, -0.36f), new Vector3(0.09f, 0.36f, 0.09f), Quaternion.identity, coat).transform
                };
            }
        }

        private static GameObject MakePart(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = rot;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            return go;
        }

        private static Material MakeMat(Color c)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            return m;
        }
    }
}
