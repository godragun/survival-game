using System.Collections;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Zone-bound terrain-grounded Infected/Zombie enemy.
    /// Automatically uses the Studio New Punch "FREE Zombie Male AAB" URP rigged prefab when assigned/present,
    /// animating skeletal limbs/torso/head procedurally relative to bind pose, with fallback to ZombieMeshFactory.
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public class ZombieEnemy : MonoBehaviour
    {
        public const string DefaultZombiePrefabPath =
            "Assets/Art/Characters/ZombieMale_AAB/Prefabs/URP/ZombieMale_AAB_URP.prefab";

        private struct RigBone
        {
            public Transform transform;
            public Quaternion bindLocalRot;
            public Vector3 localRightAxis;
            public Vector3 localUpAxis;
            public Vector3 localForwardAxis;
            public bool valid;
        }

        [Header("Visual")]
        [SerializeField] private GameObject customVisualPrefab;
        [SerializeField] private float targetModelHeight = 1.82f;

        [Header("Combat")]
        [SerializeField] private float maxHealth = 90f;
        [SerializeField] private float attackDamage = 18f;
        [SerializeField] private float attackRange = 2.15f;
        [SerializeField] private float attackCooldown = 1.35f;
        [SerializeField] private float windupSeconds = 0.32f;

        [Header("Zone Leash & Movement")]
        [SerializeField] private Vector3 zoneCenter;
        [SerializeField] private float zoneRadius = 12f;
        [SerializeField] private float aggroRadius = 10f;
        [SerializeField] private float patrolRadius = 4.5f;
        [SerializeField] private float patrolSpeed = 1.85f;
        [SerializeField] private float chaseSpeed = 4.15f;

        [Header("Loot Drop")]
        [SerializeField] private ItemId dropItem = ItemId.Medkit;

        private Transform visualRoot;
        private Renderer[] bodyRenderers;
        private MaterialPropertyBlock propertyBlock;
        private bool usingSkeletalRig;

        // Skeletal rig bones (FREE Zombie Male AAB)
        private RigBone pelvisBone;
        private RigBone spineBone;
        private RigBone chestBone;
        private RigBone headBone;
        private RigBone clavicleLBone;
        private RigBone clavicleRBone;
        private RigBone upperArmLBone;
        private RigBone upperArmRBone;
        private RigBone lowerArmLBone;
        private RigBone lowerArmRBone;
        private RigBone thighLBone;
        private RigBone thighRBone;
        private RigBone calfLBone;
        private RigBone calfRBone;

        // Fallback procedural visual pivots
        private Transform fallbackArmL;
        private Transform fallbackArmR;
        private Transform fallbackHead;

        private float currentHealth;
        private bool dead;
        private bool aggroed;
        private bool windingUp;
        private float attackCooldownTimer;
        private float flashTimer;
        private float animPhase;
        private Vector3 spawnAnchor;
        private Vector3 patrolTarget;
        private float patrolPauseTimer;
        private Transform targetPlayer;
        private int idlePoseVariant;
        private float idlePoseTimer;
        private bool searching;
        private float searchTimer;
        private float alertTelegraph;
        private bool isBruteVariant;
        private Light alertEyeLight;
        private Color baseBodyTint = Color.white;
        private float specialAbilityCooldown;
        private float rageSurgeTimer;
        private int lastAttackMove;
        private Vector3 lastHitFromDir = Vector3.back;
        private bool lastHitHeavy;
        private bool useRaycastGround;

        public bool IsDead => dead;

        public void SetIndoorGroundRaycast(bool indoor)
        {
            useRaycastGround = indoor;
        }

        public void InvestigateNoise(Vector3 noiseOrigin)
        {
            if (dead || aggroed) return;
            searching = true;
            searchTimer = 6.5f;
            patrolTarget = noiseOrigin;
            zoneCenter = Vector3.Lerp(zoneCenter, noiseOrigin, 0.25f);
        }

        public void ConfigureZone(
            Vector3 homePos,
            Vector3 center,
            float zoneRad,
            float aggroRad = 9.5f,
            ItemId lootDrop = ItemId.Medkit,
            GameObject visualPrefab = null,
            float healthMultiplier = 1f,
            float speedMultiplier = 1f,
            float scaleMultiplier = 1f)
        {
            spawnAnchor = homePos;
            zoneCenter = center;
            zoneRadius = Mathf.Max(6f, zoneRad);
            aggroRadius = Mathf.Clamp(aggroRad, 5f, zoneRadius + 1.5f);
            dropItem = lootDrop;
            if (visualPrefab != null)
            {
                customVisualPrefab = visualPrefab;
            }

            maxHealth = Mathf.Round(90f * Mathf.Max(0.5f, healthMultiplier));
            currentHealth = maxHealth;
            patrolSpeed = 1.85f * Mathf.Clamp(speedMultiplier, 0.6f, 1.6f);
            chaseSpeed = 4.15f * Mathf.Clamp(speedMultiplier, 0.6f, 1.6f);
            targetModelHeight = 1.82f * Mathf.Clamp(scaleMultiplier, 0.85f, 1.25f);
            isBruteVariant = healthMultiplier >= 1.3f;
            idlePoseVariant = Random.Range(0, 3);
            idlePoseTimer = Random.Range(1.2f, 3.4f);
            patrolRadius = Mathf.Clamp(patrolRadius * Random.Range(0.85f, 1.2f), 3.2f, 6.5f);
            if (bodyRenderers != null)
            {
                ApplyVariantLook();
            }
        }

        private void Awake()
        {
            currentHealth = maxHealth;
            spawnAnchor = transform.position;
            if (zoneCenter == Vector3.zero) zoneCenter = spawnAnchor;
            animPhase = Random.Range(0f, Mathf.PI * 2f);

            CapsuleCollider col = GetComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.95f, 0f);
            col.radius = 0.48f;
            col.height = 1.92f;
            col.isTrigger = false;

            BuildOrBindVisual();
            PickNextPatrolPoint();
        }

        private void Start()
        {
            EnsureSpawnClearance();
        }

        private void EnsureSpawnClearance()
        {
            if (dead) return;
            if (!IsBlockedAtPoint(transform.position)) return;

            for (int i = 0; i < 24; i++)
            {
                float angle = i * 2.399963f;
                float dist = 1.4f + (i / 4) * 1.15f;
                Vector3 candidate = transform.position + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                float gy = SampleGroundHeight(candidate);
                if (!useRaycastGround && gy < 0.35f) continue;
                candidate.y = gy;

                if (!IsBlockedAtPoint(candidate))
                {
                    transform.position = candidate;
                    spawnAnchor = candidate;
                    PickNextPatrolPoint();
                    return;
                }
            }
        }

        private bool IsBlockedAtPoint(Vector3 pos)
        {
            Collider[] cols = Physics.OverlapCapsule(
                pos + Vector3.up * 0.65f,
                pos + Vector3.up * 1.70f,
                0.76f,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < cols.Length; i++)
            {
                Collider c = cols[i];
                if (c == null || c is TerrainCollider) continue;
                if (c.transform.IsChildOf(transform) || c.transform == transform) continue;
                if (c.GetComponentInParent<FirstPersonPlayerController>() != null) continue;
                return true;
            }

            return false;
        }

        private void BuildOrBindVisual()
        {
            Transform existingVisual = transform.Find("ZombieVisual");
            if (existingVisual != null)
            {
                visualRoot = existingVisual;
            }
            else
            {
                GameObject prefabToUse = customVisualPrefab;
#if UNITY_EDITOR
                if (prefabToUse == null)
                {
                    prefabToUse = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultZombiePrefabPath);
                }
#endif
                if (prefabToUse != null)
                {
                    GameObject inst = Instantiate(prefabToUse, transform, false);
                    inst.name = "ZombieVisual";
                    visualRoot = inst.transform;

                    // Disable controllerless Animator so skeletal pose transforms can be driven cleanly
                    Animator anim = inst.GetComponentInChildren<Animator>(true);
                    if (anim != null && anim.runtimeAnimatorController == null)
                    {
                        anim.enabled = false;
                    }

                    // Remove any stray colliders on the visual model so CapsuleCollider handles hitboxes cleanly
                    Collider[] childCols = inst.GetComponentsInChildren<Collider>(true);
                    for (int i = 0; i < childCols.Length; i++)
                    {
                        if (childCols[i] != null) Destroy(childCols[i]);
                    }

                    NormalizeModelScaleAndGround(inst);
                }
                else
                {
                    GameObject vis = new GameObject("ZombieVisual");
                    vis.transform.SetParent(transform, false);
                    visualRoot = vis.transform;
                    ZombieMeshFactory.BuildVisual(visualRoot, out fallbackArmL, out fallbackArmR, out fallbackHead);
                }
            }

            bodyRenderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            propertyBlock = new MaterialPropertyBlock();
            ApplyVariantLook();

            // Cache skeleton bones if this is the rigged ZombieMale_AAB hierarchy
            Transform upperArmL = FindBoneRecursive(visualRoot, "upperarm_l");
            Transform upperArmR = FindBoneRecursive(visualRoot, "upperarm_r");
            if (upperArmL != null && upperArmR != null)
            {
                usingSkeletalRig = true;
                OrientSkeletalVisualForward();
                CacheRigBones();
                ApplyPose(armPitchOffset: 0f, swingPhase: 0f, strideAmount: 0f, attackSwing: 0f);

                ZombieFootIK footIk = GetComponent<ZombieFootIK>();
                if (footIk == null) footIk = gameObject.AddComponent<ZombieFootIK>();
                footIk.Bind(
                    thighLBone.valid ? thighLBone.transform : null,
                    calfLBone.valid ? calfLBone.transform : null,
                    thighRBone.valid ? thighRBone.transform : null,
                    calfRBone.valid ? calfRBone.transform : null);
            }
            else
            {
                usingSkeletalRig = false;
                if (fallbackArmL == null) fallbackArmL = visualRoot.Find("ArmPivot_L");
                if (fallbackArmR == null) fallbackArmR = visualRoot.Find("ArmPivot_R");
                if (fallbackHead == null) fallbackHead = visualRoot.Find("HeadPivot");
            }

            EnsureAlertEye();
        }

        private void ApplyVariantLook()
        {
            if (bodyRenderers == null || propertyBlock == null) return;
            baseBodyTint = isBruteVariant
                ? new Color(0.72f, 0.42f, 0.38f)
                : Color.Lerp(Color.white, new Color(0.78f, 0.86f, 0.72f), Random.Range(0.15f, 0.45f));

            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                Renderer r = bodyRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_BaseColor", baseBodyTint);
                propertyBlock.SetColor("_Color", baseBodyTint);
                if (isBruteVariant)
                {
                    propertyBlock.SetColor("_EmissionColor", new Color(0.35f, 0.05f, 0.02f) * 0.45f);
                }

                r.SetPropertyBlock(propertyBlock);
            }
        }

        private void EnsureAlertEye()
        {
            if (alertEyeLight != null) return;
            GameObject go = new GameObject("AlertEyeGlow");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.55f, 0.28f);
            alertEyeLight = go.AddComponent<Light>();
            alertEyeLight.type = LightType.Point;
            alertEyeLight.color = new Color(1f, 0.18f, 0.08f);
            alertEyeLight.range = 3.2f;
            alertEyeLight.intensity = 0f;
        }

        private void NormalizeModelScaleAndGround(GameObject inst)
        {
            Renderer[] renderers = inst.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].enabled)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }

            float currentHeight = Mathf.Max(0.1f, bounds.size.y);
            float scale = targetModelHeight / currentHeight;
            inst.transform.localScale = Vector3.one * scale;

            // Ground feet directly on transform.position.y
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].enabled)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }

            float minYDelta = transform.position.y - bounds.min.y;
            inst.transform.position += new Vector3(0f, minYDelta, 0f);
        }

        private void OrientSkeletalVisualForward()
        {
            Transform head = FindBoneRecursive(visualRoot, "head");
            Transform eyeL = FindBoneRecursive(visualRoot, "unrealEye_L");
            if (head == null || eyeL == null) return;

            Vector3 eyeDir = eyeL.position - head.position;
            eyeDir.y = 0f;
            if (eyeDir.sqrMagnitude < 0.0001f) return;

            float angleToForward = Vector3.SignedAngle(eyeDir.normalized, transform.forward, Vector3.up);
            visualRoot.Rotate(0f, angleToForward, 0f, Space.World);
        }

        private void CacheRigBones()
        {
            pelvisBone = CaptureBone("pelvis");
            spineBone = CaptureBone("spine_01");
            chestBone = CaptureBone("spine_02");
            headBone = CaptureBone("head");
            clavicleLBone = CaptureBone("clavicle_l");
            clavicleRBone = CaptureBone("clavicle_r");
            upperArmLBone = CaptureBone("upperarm_l");
            upperArmRBone = CaptureBone("upperarm_r");
            lowerArmLBone = CaptureBone("lowerarm_l");
            lowerArmRBone = CaptureBone("lowerarm_r");
            thighLBone = CaptureBone("thigh_l");
            thighRBone = CaptureBone("thigh_r");
            calfLBone = CaptureBone("calf_l");
            calfRBone = CaptureBone("calf_r");
        }

        private RigBone CaptureBone(string boneName)
        {
            Transform t = FindBoneRecursive(visualRoot, boneName);
            if (t == null || t.parent == null)
            {
                return default;
            }

            return new RigBone
            {
                transform = t,
                bindLocalRot = t.localRotation,
                localRightAxis = t.parent.InverseTransformDirection(transform.right).normalized,
                localUpAxis = t.parent.InverseTransformDirection(transform.up).normalized,
                localForwardAxis = t.parent.InverseTransformDirection(transform.forward).normalized,
                valid = true
            };
        }

        private static Transform FindBoneRecursive(Transform parent, string targetName)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == targetName) return c;
                Transform nested = FindBoneRecursive(c, targetName);
                if (nested != null) return nested;
            }

            return null;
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

            if (specialAbilityCooldown > 0f)
            {
                specialAbilityCooldown -= Time.deltaTime;
            }

            if (rageSurgeTimer > 0f)
            {
                rageSurgeTimer -= Time.deltaTime;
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
                bool playerInZone = playerDistFromZone <= zoneRadius + 2.0f;

                if (playerInZone && playerDist <= aggroRadius)
                {
                    if (!aggroed)
                    {
                        aggroed = true;
                        searching = false;
                        alertTelegraph = 0.55f;
                        ProceduralSfx.PlayAtPoint("zombie_groan", transform.position + Vector3.up * 1.4f, 0.55f);
                        AlertNearbyPack(8.0f);
                    }

                    shouldChase = true;
                }
                else if (aggroed && playerInZone && playerDist <= aggroRadius + 4.5f)
                {
                    shouldChase = true;
                }
                else if (aggroed)
                {
                    // Lost line-of-sight / left aggro — brief search before returning to patrol
                    aggroed = false;
                    searching = true;
                    searchTimer = Random.Range(1.8f, 3.4f);
                    PickNextPatrolPoint();
                }
            }

            if (alertTelegraph > 0f)
            {
                alertTelegraph -= Time.deltaTime;
            }

            if (alertEyeLight != null)
            {
                float eyeTarget = (aggroed || alertTelegraph > 0f) ? (isBruteVariant ? 2.4f : 1.6f) : 0f;
                alertEyeLight.intensity = Mathf.MoveTowards(alertEyeLight.intensity, eyeTarget, Time.deltaTime * 8f);
            }

            if (shouldChase && targetPlayer != null && !windingUp)
            {
                // Brief telegraph pose before charging
                if (alertTelegraph > 0.2f)
                {
                    FaceTarget(targetPlayer.position);
                    ApplyPose(armPitchOffset: -28f, swingPhase: Time.time * 3f, strideAmount: 0.15f, attackSwing: -0.6f);
                }
                else if (isBruteVariant && playerDist > attackRange && playerDist <= 4.8f && specialAbilityCooldown <= 0f)
                {
                    FaceTarget(targetPlayer.position);
                    StartCoroutine(BruteToxicRoarRoutine());
                }
                else if (!isBruteVariant && playerDist > attackRange + 0.35f && playerDist <= 4.3f && specialAbilityCooldown <= 0f && Random.value < 0.04f)
                {
                    FaceTarget(targetPlayer.position);
                    StartCoroutine(ShamblerLungeDiveRoutine());
                }
                else if (playerDist <= attackRange)
                {
                    FaceTarget(targetPlayer.position);
                    if (attackCooldownTimer <= 0f)
                    {
                        StartNextAttackMove();
                    }
                    else
                    {
                        AnimateIdle();
                    }
                }
                else
                {
                    FaceTarget(targetPlayer.position);
                    float curSpeed = chaseSpeed * (rageSurgeTimer > 0f ? 1.38f : 1f);
                    MoveToward(targetPlayer.position, curSpeed);
                    AnimateWalk(curSpeed, agroArms: true);
                }
            }
            else if (searching && !windingUp)
            {
                searchTimer -= Time.deltaTime;
                UpdatePatrol(searchPace: true);
                if (searchTimer <= 0f)
                {
                    searching = false;
                }
            }
            else if (!windingUp)
            {
                UpdatePatrol(searchPace: false);
            }

            SnapToGround();
        }

        private void UpdatePatrol(bool searchPace)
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
                patrolPauseTimer = searchPace
                    ? Random.Range(0.25f, 0.7f)
                    : Random.Range(0.7f, 2.6f);
                idlePoseVariant = Random.Range(0, 3);
                PickNextPatrolPoint();
                return;
            }

            FaceTarget(patrolTarget);
            float speed = searchPace ? patrolSpeed * 1.35f : patrolSpeed;
            MoveToward(patrolTarget, speed);
            AnimateWalk(speed * 0.72f, agroArms: searchPace);
        }

        private void PickNextPatrolPoint()
        {
            // Prefer varied arcs instead of pure random disk for more natural pacing
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(patrolRadius * 0.35f, patrolRadius);
            Vector3 candidate = spawnAnchor + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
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

            // Soft separation from sibling zombies so packs don't stack on top of each other
            Vector3 separation = ComputeZombieSeparation();
            Vector3 desiredDir = (dir.normalized + separation * 0.85f);
            desiredDir.y = 0f;
            if (desiredDir.sqrMagnitude < 0.001f) desiredDir = dir;
            desiredDir.Normalize();

            float stepDist = speed * Time.deltaTime;
            Vector3 moveDir = desiredDir;
            Vector3 next = transform.position + moveDir * stepDist;

            // Smoothly steer around barrels, trees, rocks, and buildings instead of clipping or stalling
            if (IsObstacleBlocking(transform.position, moveDir, stepDist + 0.30f, out Vector3 hitNormal))
            {
                bool routed = false;
                float[] detourAngles = { 46f, -46f, 76f, -76f };
                for (int i = 0; i < detourAngles.Length; i++)
                {
                    Vector3 alt = Quaternion.Euler(0f, detourAngles[i], 0f) * moveDir;
                    if (!IsObstacleBlocking(transform.position, alt, stepDist + 0.25f, out _))
                    {
                        next = transform.position + alt * (stepDist * 0.82f);
                        routed = true;
                        break;
                    }
                }

                if (!routed)
                {
                    Vector3 slideDir = Vector3.ProjectOnPlane(moveDir, hitNormal);
                    slideDir.y = 0f;
                    if (slideDir.sqrMagnitude > 0.05f && !IsObstacleBlocking(transform.position, slideDir.normalized, stepDist + 0.18f, out _))
                    {
                        next = transform.position + slideDir.normalized * (stepDist * 0.7f);
                    }
                    else
                    {
                        PickNextPatrolPoint();
                        return;
                    }
                }
            }

            float groundY = SampleGroundHeight(next);
            if (!useRaycastGround && groundY < 0.18f)
            {
                PickNextPatrolPoint();
                return;
            }

            next.y = groundY;
            transform.position = next;
        }

        private Vector3 ComputeZombieSeparation()
        {
            Vector3 push = Vector3.zero;
            if (transform.parent == null) return push;

            ZombieEnemy[] peers = transform.parent.GetComponentsInChildren<ZombieEnemy>(false);
            for (int i = 0; i < peers.Length; i++)
            {
                ZombieEnemy peer = peers[i];
                if (peer == null || peer == this || peer.dead) continue;
                Vector3 diff = transform.position - peer.transform.position;
                diff.y = 0f;
                float dSq = diff.sqrMagnitude;
                if (dSq < 1.55f * 1.55f)
                {
                    Vector3 dir = dSq > 0.0001f
                        ? diff.normalized
                        : Quaternion.Euler(0f, (transform.GetSiblingIndex() * 53) % 360, 0f) * Vector3.forward;
                    push += dir * (1.55f - Mathf.Sqrt(Mathf.Max(0.001f, dSq)));
                }
            }
            return push;
        }

        private bool IsObstacleBlocking(Vector3 fromPos, Vector3 dir, float distance, out Vector3 hitNormal)
        {
            hitNormal = Vector3.zero;
            Vector3 origin = fromPos + Vector3.up * 0.95f;
            RaycastHit[] hits = Physics.SphereCastAll(origin, 0.36f, dir, distance, ~0, QueryTriggerInteraction.Ignore);
            float closest = float.MaxValue;
            bool blocked = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i].collider;
                if (c == null || c is TerrainCollider) continue;
                if (c.transform.IsChildOf(transform) || c.transform == transform) continue;
                if (c.GetComponentInParent<ZombieEnemy>() != null) continue;
                if (c.CompareTag("Player") || c.GetComponentInParent<FirstPersonPlayerController>() != null) continue;
                if (hits[i].distance < closest)
                {
                    closest = hits[i].distance;
                    hitNormal = hits[i].normal;
                    blocked = true;
                }
            }

            return blocked;
        }

        private void SnapToGround()
        {
            Vector3 sep = ComputeZombieSeparation();
            if (sep.sqrMagnitude > 0.01f)
            {
                Vector3 nudged = transform.position + Vector3.ClampMagnitude(sep, 1.2f) * (Time.deltaTime * 1.6f);
                if (!IsBlockedAtPoint(nudged))
                {
                    transform.position = nudged;
                }
            }
            float y = SampleGroundHeight(transform.position);
            Vector3 p = transform.position;
            p.y = y;
            transform.position = p;
        }

        private float SampleGroundHeight(Vector3 pos)
        {
            if (useRaycastGround)
            {
                RaycastHit[] hits = Physics.RaycastAll(pos + Vector3.up * 1.45f, Vector3.down, 6.5f, ~0, QueryTriggerInteraction.Ignore);
                float bestY = float.MinValue;
                bool found = false;
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider c = hits[i].collider;
                    if (c == null || c.transform.IsChildOf(transform) || c.transform == transform) continue;
                    if (c.GetComponentInParent<FirstPersonPlayerController>() != null) continue;
                    if (!found || hits[i].point.y > bestY)
                    {
                        bestY = hits[i].point.y;
                        found = true;
                    }
                }
                if (found) return bestY;
                return pos.y;
            }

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
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 8.5f);
            }
        }

        private void StartNextAttackMove()
        {
            lastAttackMove = (lastAttackMove + 1) % 2;

            if (isBruteVariant)
            {
                if (lastAttackMove == 0)
                {
                    StartCoroutine(BruteHeavySlamRoutine());
                }
                else
                {
                    StartCoroutine(QuickSlashComboRoutine(heavyDouble: true));
                }
            }
            else
            {
                if (lastAttackMove == 0 || specialAbilityCooldown > 0f)
                {
                    StartCoroutine(QuickSlashComboRoutine(heavyDouble: false));
                }
                else
                {
                    StartCoroutine(ShamblerLungeDiveRoutine());
                }
            }
        }

        private IEnumerator QuickSlashComboRoutine(bool heavyDouble)
        {
            windingUp = true;
            attackCooldownTimer = attackCooldown;
            float windup = heavyDouble ? 0.34f : 0.24f;

            // Left arm swipe windup
            float elapsed = 0f;
            while (elapsed < windup && !dead)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / windup);
                ApplyAttackAsymmetric(leftArmDeg: -52f * t, rightArmDeg: 18f * t, spinePitch: -12f * t, spineYaw: -22f * t);
                yield return null;
            }

            if (!dead)
            {
                ApplyAttackAsymmetric(leftArmDeg: 48f, rightArmDeg: -10f, spinePitch: 18f, spineYaw: 28f);
                TryDealMeleeDamage(heavyDouble ? attackDamage * 0.9f : 14f, attackRange + 0.55f, "Slashed by an Infected!");
            }

            yield return new WaitForSeconds(0.14f);

            // Follow-up second arm riposte swipe
            if (!dead && targetPlayer != null && HorizontalDistance(transform.position, targetPlayer.position) <= attackRange + 1.1f)
            {
                float t2 = 0f;
                while (t2 < 0.16f && !dead)
                {
                    t2 += Time.deltaTime;
                    ApplyAttackAsymmetric(leftArmDeg: 14f, rightArmDeg: -54f * (t2 / 0.16f), spinePitch: -8f, spineYaw: 24f);
                    yield return null;
                }

                if (!dead)
                {
                    ApplyAttackAsymmetric(leftArmDeg: -10f, rightArmDeg: 52f, spinePitch: 18f, spineYaw: -26f);
                    TryDealMeleeDamage(heavyDouble ? attackDamage * 0.85f : 12f, attackRange + 0.65f, "Torn apart by an Infected combo!");
                }
            }

            yield return new WaitForSeconds(0.14f);
            windingUp = false;
        }

        private IEnumerator ShamblerLungeDiveRoutine()
        {
            windingUp = true;
            attackCooldownTimer = attackCooldown * 1.15f;
            specialAbilityCooldown = 4.8f;

            ProceduralSfx.PlayAtPoint("zombie_groan", transform.position + Vector3.up * 1.4f, 0.7f);
            float wind = 0.36f;
            float elapsed = 0f;
            while (elapsed < wind && !dead)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / wind);
                ApplyPose(armPitchOffset: -36f * t, swingPhase: Time.time * 4f, strideAmount: 0.2f, attackSwing: -t);
                yield return null;
            }

            // Fast forward claw lunge
            float lungeTime = 0.24f;
            float lungeElapsed = 0f;
            bool hitLanded = false;
            while (lungeElapsed < lungeTime && !dead)
            {
                lungeElapsed += Time.deltaTime;
                Vector3 fwd = transform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.001f && !IsObstacleBlocking(transform.position, fwd.normalized, 0.55f, out _))
                {
                    Vector3 stepPos = transform.position + fwd.normalized * (9.5f * Time.deltaTime);
                    float gy = SampleGroundHeight(stepPos);
                    if (gy >= 0.18f && HorizontalDistance(zoneCenter, stepPos) <= zoneRadius + 1.5f)
                    {
                        stepPos.y = gy;
                        transform.position = stepPos;
                    }
                }

                ApplyPose(armPitchOffset: 32f, swingPhase: Time.time * 5f, strideAmount: 0.8f, attackSwing: 1f);
                if (!hitLanded && targetPlayer != null && HorizontalDistance(transform.position, targetPlayer.position) <= attackRange + 0.45f)
                {
                    hitLanded = true;
                    TryDealMeleeDamage(20f, attackRange + 0.65f, "Ambushed by an Infected lunge!");
                }

                yield return null;
            }

            yield return new WaitForSeconds(0.18f);
            windingUp = false;
        }

        private IEnumerator BruteHeavySlamRoutine()
        {
            windingUp = true;
            attackCooldownTimer = attackCooldown * 1.25f;

            ProceduralSfx.PlayAtPoint("zombie_groan", transform.position + Vector3.up * 1.5f, 0.85f);
            float wind = 0.52f;
            float elapsed = 0f;
            while (elapsed < wind && !dead)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / wind);
                ApplyAttackAsymmetric(leftArmDeg: -72f * t, rightArmDeg: -72f * t, spinePitch: -18f * t, spineYaw: 0f);
                yield return null;
            }

            if (!dead)
            {
                ApplyAttackAsymmetric(leftArmDeg: 68f, rightArmDeg: 68f, spinePitch: 30f, spineYaw: 0f);
                ProceduralVfxFactory.SpawnShockwaveRing(
                    "VFX_BruteSlamDust",
                    transform.position + transform.forward * 0.9f + Vector3.up * 0.25f,
                    new Color(0.76f, 0.65f, 0.46f, 0.85f),
                    new Color(0.45f, 0.35f, 0.24f, 0.5f),
                    speed: 5.5f, size: 0.45f);
                ProceduralSfx.PlayAtPoint("crate_break", transform.position, 0.8f);

                if (targetPlayer != null && HorizontalDistance(transform.position, targetPlayer.position) <= attackRange + 1.25f)
                {
                    TryDealMeleeDamage(attackDamage * 1.45f, attackRange + 1.35f, "Crushed by a Brute Infected slam!");
                    FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(2.6f, Random.Range(-1.4f, 1.4f), 2.2f);
                }
            }

            yield return new WaitForSeconds(0.28f);
            windingUp = false;
        }

        private IEnumerator BruteToxicRoarRoutine()
        {
            windingUp = true;
            specialAbilityCooldown = 6.8f;
            attackCooldownTimer = 0.85f;

            ProceduralSfx.PlayAtPoint("zombie_groan", transform.position + Vector3.up * 1.6f, 0.95f);
            float elapsed = 0f;
            while (elapsed < 0.44f && !dead)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / 0.44f);
                ApplyAttackAsymmetric(leftArmDeg: -35f * t, rightArmDeg: -35f * t, spinePitch: -26f * t, spineYaw: Mathf.Sin(t * 14f) * 8f);
                yield return null;
            }

            if (!dead)
            {
                rageSurgeTimer = 2.4f;
                ProceduralVfxFactory.SpawnShockwaveRing(
                    "VFX_ToxicSporeRoar",
                    transform.position + Vector3.up * 1.15f,
                    new Color(0.55f, 0.95f, 0.25f, 0.9f),
                    new Color(0.24f, 0.58f, 0.14f, 0.65f),
                    speed: 5.0f, size: 0.48f);

                if (targetPlayer != null && HorizontalDistance(transform.position, targetPlayer.position) <= 3.6f)
                {
                    TryDealMeleeDamage(12f, 3.8f, "Overwhelmed by Brute Infected spores!");
                }
            }

            yield return new WaitForSeconds(0.18f);
            windingUp = false;
        }

        private void TryDealMeleeDamage(float dmg, float maxDist, string deathMsg)
        {
            if (targetPlayer == null) return;
            if (HorizontalDistance(transform.position, targetPlayer.position) <= maxDist)
            {
                PlayerHealth health = targetPlayer.GetComponent<PlayerHealth>() ?? targetPlayer.GetComponentInParent<PlayerHealth>();
                health?.TakeDamage(dmg, transform.position, deathMsg);
            }
        }

        private void ApplyAttackAsymmetric(float leftArmDeg, float rightArmDeg, float spinePitch, float spineYaw)
        {
            if (!usingSkeletalRig)
            {
                if (fallbackArmL != null) fallbackArmL.localRotation = Quaternion.Euler(-70f + leftArmDeg, 4f, -6f);
                if (fallbackArmR != null) fallbackArmR.localRotation = Quaternion.Euler(-70f + rightArmDeg, -4f, 6f);
                return;
            }

            RotateBone(spineBone, 12f + spinePitch * 0.5f, spineYaw * 0.5f, 0f);
            RotateBone(chestBone, 8f + spinePitch * 0.5f, spineYaw * 0.5f, 0f);
            RotateBone(headBone, 8f + spinePitch * 0.3f, spineYaw * 0.4f, 0f);
            RotateBone(clavicleLBone, 0f, 10f, -12f);
            RotateBone(clavicleRBone, 0f, -10f, 12f);
            RotateBone(upperArmLBone, -76f + leftArmDeg, 0f, -26f);
            RotateBone(upperArmRBone, -76f + rightArmDeg, 0f, 26f);
            RotateBone(lowerArmLBone, -24f, 0f, 0f);
            RotateBone(lowerArmRBone, -24f, 0f, 0f);
        }

        public void AlertFromPack()
        {
            if (dead) return;
            aggroed = true;
        }

        private void AlertNearbyPack(float radius)
        {
            if (transform.parent == null) return;
            float rSq = radius * radius;
            ZombieEnemy[] peers = transform.parent.GetComponentsInChildren<ZombieEnemy>(false);
            for (int i = 0; i < peers.Length; i++)
            {
                ZombieEnemy peer = peers[i];
                if (peer == null || peer == this || peer.IsDead) continue;
                if ((peer.transform.position - transform.position).sqrMagnitude <= rSq)
                {
                    peer.AlertFromPack();
                }
            }
        }

        public void TakeHit(float damage, Vector3 attackerWorldPos, bool isHeavyFinisher = false)
        {
            if (dead) return;

            currentHealth = Mathf.Max(0f, currentHealth - Mathf.Max(1f, damage));
            aggroed = true;
            AlertNearbyPack(9.0f);
            flashTimer = 0.22f;
            ApplyHitFlash(1f);

            Vector3 away = transform.position - attackerWorldPos;
            away.y = 0f;
            if (away.sqrMagnitude > 0.001f) lastHitFromDir = away.normalized;
            lastHitHeavy = isHeavyFinisher;

            ProceduralVfxFactory.SpawnBloodSpray(transform.position + Vector3.up * 1.15f);
            ProceduralSfx.PlayAtPoint("zombie_hit", transform.position + Vector3.up * 1.2f, isHeavyFinisher ? 0.95f : 0.8f);

            // Knockback away from sword strike (respecting walls & props)
            if (away.sqrMagnitude > 0.001f)
            {
                Vector3 pushDir = away.normalized;
                float pushDist = isHeavyFinisher ? 1.15f : 0.65f;
                if (!IsObstacleBlocking(transform.position, pushDir, pushDist + 0.12f, out _))
                {
                    Vector3 pushed = transform.position + pushDir * pushDist;
                    float groundY = SampleGroundHeight(pushed);
                    if (groundY >= 0.1f)
                    {
                        pushed.y = groundY;
                        transform.position = pushed;
                    }
                }
            }

            if (currentHealth <= 0f)
            {
                Die();
            }
            else
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                    $"Infected Struck! ({Mathf.CeilToInt(currentHealth)}/{Mathf.RoundToInt(maxHealth)} HP)", 1.35f);
            }
        }

        private void Die()
        {
            dead = true;
            StopAllCoroutines();

            ZombieFootIK ik = GetComponentInChildren<ZombieFootIK>();
            if (ik != null) ik.enabled = false;

            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            ProceduralVfxFactory.SpawnArterialDeathSpray(transform.position + Vector3.up * 1.15f, lastHitFromDir);
            SpawnGroundBloodPool();
            ProceduralSfx.PlayAtPoint("zombie_kill", transform.position + Vector3.up * 1.2f, 0.96f);
            VoiceAndEffortAudio.PlayEffortGrunt(transform.position + Vector3.up * 1.2f, 0.72f, 0.65f, 0.78f);
            FindAnyObjectByType<ObjectiveTracker>()?.NotifyZombieDefeated();
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Infected Defeated! Loot dropped nearby.", 2.2f);
            SpawnLootDrop();
            StartCoroutine(DeathFallRoutine());
        }

        private void SpawnGroundBloodPool()
        {
            GameObject pool = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pool.name = "BloodPool";
            Collider pc = pool.GetComponent<Collider>();
            if (pc != null) Destroy(pc);

            float groundY = SampleGroundHeight(transform.position) + 0.025f;
            pool.transform.position = new Vector3(transform.position.x, groundY, transform.position.z);
            pool.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            pool.transform.localScale = Vector3.one * 0.35f;

            Renderer pr = pool.GetComponent<Renderer>();
            if (pr != null)
            {
                Material m = new Material(ProceduralVfxFactory.GetSoftParticleMaterial());
                Color bloodCol = new Color(0.42f, 0.03f, 0.03f, 0.85f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", bloodCol);
                if (m.HasProperty("_Color")) m.SetColor("_Color", bloodCol);
                pr.sharedMaterial = m;
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            StartCoroutine(AnimateBloodPool(pool));
        }

        private IEnumerator AnimateBloodPool(GameObject pool)
        {
            float t = 0f;
            float targetScale = isBruteVariant ? 2.15f : 1.75f;
            while (t < 0.7f && pool != null)
            {
                t += Time.deltaTime;
                float s = Mathf.Lerp(0.35f, targetScale, Mathf.SmoothStep(0f, 1f, t / 0.7f));
                pool.transform.localScale = Vector3.one * s;
                yield return null;
            }

            Destroy(pool, 3.2f);
        }

        private void SpawnLootDrop()
        {
            if (dropItem == ItemId.None) return;

            GameObject drop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            drop.name = $"Drop_{dropItem}";
            drop.transform.position = transform.position + Vector3.up * 0.55f;
            drop.transform.localScale = dropItem == ItemId.Medkit
                ? new Vector3(0.45f, 0.30f, 0.36f)
                : new Vector3(0.40f, 0.24f, 0.24f);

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
                    m.SetColor("_EmissionColor", col * 0.7f);
                }

                r.sharedMaterial = m;
            }

            CollectibleItem item = drop.AddComponent<CollectibleItem>();
            item.Configure(dropItem);
        }

        private IEnumerator DeathFallRoutine()
        {
            // 4 varied dramatic death styles (weighted toward backward/spin when felled by heavy finisher)
            int style = lastHitHeavy
                ? (Random.value < 0.55f ? 0 : 2)
                : Random.Range(0, 4);

            Quaternion start = transform.rotation;
            Vector3 startPos = transform.position;

            if (style == 3)
            {
                // Style 4: Dramatic Knee-Drop clutch -> topple
                float dropT = 0f;
                while (dropT < 0.30f)
                {
                    dropT += Time.deltaTime;
                    float k = Mathf.Clamp01(dropT / 0.30f);
                    transform.position = startPos + Vector3.down * (0.42f * k);
                    if (usingSkeletalRig)
                    {
                        RotateBone(calfLBone, 85f * k, 0f, 0f);
                        RotateBone(calfRBone, 85f * k, 0f, 0f);
                        RotateBone(spineBone, 28f * k, 0f, 0f);
                        RotateBone(upperArmLBone, -40f * k, 0f, -55f);
                        RotateBone(upperArmRBone, -40f * k, 0f, 55f);
                    }
                    yield return null;
                }

                yield return new WaitForSeconds(0.14f);
                Quaternion kStart = transform.rotation;
                Quaternion kEnd = kStart * Quaternion.Euler(82f, Random.Range(-18f, 18f), Random.Range(-15f, 15f));
                float fT = 0f;
                while (fT < 0.38f)
                {
                    fT += Time.deltaTime;
                    transform.rotation = Quaternion.Slerp(kStart, kEnd, Mathf.SmoothStep(0f, 1f, fT / 0.38f));
                    yield return null;
                }
            }
            else
            {
                Quaternion end;
                float fallDuration;
                if (style == 0)
                {
                    // Style 1: Backward launch collapse (flung arms wide, crashes onto back)
                    end = start * Quaternion.Euler(-86f, Random.Range(-16f, 16f), Random.Range(-12f, 12f));
                    fallDuration = 0.44f;
                }
                else if (style == 1)
                {
                    // Style 2: Double-fold faceplant crumple
                    end = start * Quaternion.Euler(86f, Random.Range(-12f, 12f), Random.Range(-10f, 10f));
                    fallDuration = 0.50f;
                }
                else
                {
                    // Style 3: Spinning side sweep from heavy blade momentum
                    float dirSign = Random.value < 0.5f ? 1f : -1f;
                    end = start * Quaternion.Euler(Random.Range(-18f, 18f), dirSign * Random.Range(115f, 155f), dirSign * 84f);
                    fallDuration = 0.48f;
                }

                float t = 0f;
                while (t < fallDuration)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / fallDuration);
                    float eased = k * k;
                    transform.rotation = Quaternion.Slerp(start, end, eased);

                    if (usingSkeletalRig && style == 0)
                    {
                        RotateBone(upperArmLBone, -110f * k, 0f, -15f);
                        RotateBone(upperArmRBone, -110f * k, 0f, 15f);
                    }
                    else if (usingSkeletalRig && style == 1)
                    {
                        RotateBone(spineBone, 42f * k, 0f, 0f);
                        RotateBone(headBone, 32f * k, 0f, 0f);
                    }

                    yield return null;
                }
            }

            yield return new WaitForSeconds(2.6f);
            Destroy(gameObject);
        }

        private void AnimateWalk(float speedFactor, bool agroArms)
        {
            animPhase += Time.deltaTime * (3.6f + speedFactor);
            ApplyPose(armPitchOffset: agroArms ? -8f : 12f, swingPhase: animPhase, strideAmount: 1f, attackSwing: 0f);
        }

        private void AnimateIdle()
        {
            animPhase += Time.deltaTime * 1.9f;
            idlePoseTimer -= Time.deltaTime;
            if (idlePoseTimer <= 0f)
            {
                idlePoseVariant = (idlePoseVariant + 1 + Random.Range(0, 2)) % 3;
                idlePoseTimer = Random.Range(1.4f, 3.8f);
            }

            float arm = idlePoseVariant switch
            {
                0 => 10f + Mathf.Sin(animPhase) * 4f,          // sway / breathe
                1 => -6f + Mathf.Sin(animPhase * 1.4f) * 8f,   // look-around reach
                _ => 18f + Mathf.Abs(Mathf.Sin(animPhase * 2.1f)) * 10f // scratch / stumble
            };
            ApplyPose(armPitchOffset: arm, swingPhase: animPhase, strideAmount: idlePoseVariant == 2 ? 0.15f : 0f, attackSwing: 0f);
        }

        private void ApplyPose(float armPitchOffset, float swingPhase, float strideAmount, float attackSwing)
        {
            if (usingSkeletalRig)
            {
                float walkSin = Mathf.Sin(swingPhase) * strideAmount;
                float idleSway = Mathf.Sin(swingPhase * 0.75f);

                // Hunched undead torso & creepy neck tilt
                RotateBone(spineBone, 12f + Mathf.Abs(walkSin) * 4f, idleSway * 5f, idleSway * 3f);
                RotateBone(chestBone, 8f + (attackSwing < 0f ? attackSwing * 14f : attackSwing * 18f), -idleSway * 4f, 0f);
                RotateBone(headBone, 10f + idleSway * 4f, Mathf.Sin(swingPhase * 0.5f) * 10f, Mathf.Cos(swingPhase * 0.65f) * 14f);

                // Bring shoulders slightly forward from A-pose and raise both zombie arms forward (-76 deg around +X)
                RotateBone(clavicleLBone, 0f, 10f, -12f);
                RotateBone(clavicleRBone, 0f, -10f, 12f);

                float armPitch = -76f + armPitchOffset;
                RotateBone(upperArmLBone, armPitch + walkSin * 14f, 0f, -26f);
                RotateBone(upperArmRBone, armPitch - walkSin * 14f, 0f, 26f);
                RotateBone(lowerArmLBone, -18f - Mathf.Max(0f, walkSin) * 10f, 0f, 0f);
                RotateBone(lowerArmRBone, -18f - Mathf.Max(0f, -walkSin) * 10f, 0f, 0f);

                // Shambling legs & knee bend
                RotateBone(thighLBone, -walkSin * 28f, 0f, 0f);
                RotateBone(thighRBone, walkSin * 28f, 0f, 0f);
                RotateBone(calfLBone, Mathf.Max(4f, walkSin * 34f), 0f, 0f);
                RotateBone(calfRBone, Mathf.Max(4f, -walkSin * 34f), 0f, 0f);
                return;
            }

            // Fallback non-rigged visuals
            float sway = Mathf.Sin(swingPhase) * (strideAmount > 0.1f ? 9f : 3.5f);
            if (fallbackArmL != null) fallbackArmL.localRotation = Quaternion.Euler(-70f + sway + armPitchOffset, 4f, -6f);
            if (fallbackArmR != null) fallbackArmR.localRotation = Quaternion.Euler(-74f - sway + armPitchOffset, -4f, 6f);
            if (fallbackHead != null) fallbackHead.localRotation = Quaternion.Euler(sway * 0.4f, 0f, sway * 0.4f);
        }

        private static void RotateBone(RigBone bone, float pitchDeg, float yawDeg, float rollDeg)
        {
            if (!bone.valid || bone.transform == null) return;

            Quaternion delta = Quaternion.AngleAxis(pitchDeg, bone.localRightAxis)
                             * Quaternion.AngleAxis(yawDeg, bone.localUpAxis)
                             * Quaternion.AngleAxis(rollDeg, bone.localForwardAxis);
            bone.transform.localRotation = delta * bone.bindLocalRot;
        }

        private void ApplyHitFlash(float amount)
        {
            if (bodyRenderers == null || propertyBlock == null) return;
            Color flash = Color.Lerp(Color.black, new Color(0.95f, 0.14f, 0.1f) * 1.85f, amount);
            Color tint = Color.Lerp(baseBodyTint, new Color(1f, 0.48f, 0.48f), amount);
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                Renderer r = bodyRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_EmissionColor", flash);
                propertyBlock.SetColor("_BaseColor", tint);
                propertyBlock.SetColor("_Color", tint);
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
