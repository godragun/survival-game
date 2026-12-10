using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Gamora.LastSignal
{
    public enum FirearmType
    {
        DragonSlayerSniper = 0,
        AssaultRifle = 1,
        PumpShotgun = 2,
        TacticalPistol = 3
    }

    /// <summary>
    /// Controls the Low Poly Guns Collection arsenal:
    /// [5] Equip/Cycle Unlocked Guns • [LMB] Fire (single/auto/buckshot) • [RMB] Aim-Down-Sights • [R] Reload • [1-4/X] Melee.
    /// </summary>
    public class FirearmController : MonoBehaviour
    {
        private const int MagazineSize = 8;

        [Header("Low Poly Gun Models & Materials")]
        [SerializeField] private GameObject dragonSlayerPrefab;
        [SerializeField] private GameObject assaultRiflePrefab;
        [SerializeField] private GameObject pumpShotgunPrefab;
        [SerializeField] private GameObject tacticalPistolPrefab;
        [SerializeField] private Material dragonSlayerMaterial;
        [SerializeField] private Material assaultRifleMaterial;
        [SerializeField] private Material pumpShotgunMaterial;
        [SerializeField] private Material tacticalPistolMaterial;

        [Header("Stats")]
        [SerializeField] private float fireCooldown = 0.34f;
        [SerializeField] private float reloadDuration = 0.95f;
        [SerializeField] private float range = 95f;
        [SerializeField] private float baseDamage = 68f;

        private InventorySystem inventory;
        private FirstPersonPlayerController playerController;
        private SurvivalSwordController meleeController;
        private Camera playerCamera;
        private Transform riflePivot;
        private GameObject rifleVisualRoot;
        private Transform muzzlePoint;
        private GameHUD hud;

        private FirearmType activeGun = FirearmType.DragonSlayerSniper;
        private bool equipped;
        private int magazineAmmo = 8;
        private float fireTimer;
        private float reloadTimer;
        private float recoilOffset;
        private bool isAiming;
        private Light muzzleFlashLight;
        private float muzzleFlashTimer;
        private int gunCheatStep;
        private float gunCheatResetTimer;
        private static Material cachedTracerMat;
        private static ZombieEnemy[] cachedZombies;
        private static float nextZombieCacheTime;

        public bool HasRifle => inventory != null && (
            inventory.HasItem(ItemId.IronRidgeRifle) ||
            inventory.HasItem(ItemId.AssaultRifle) ||
            inventory.HasItem(ItemId.PumpShotgun) ||
            inventory.HasItem(ItemId.TacticalPistol));
        public bool IsRifleEquipped => equipped && HasRifle;
        public int MagazineAmmo => magazineAmmo;
        public FirearmType ActiveGun => activeGun;

        public void SetGunPrefabs(GameObject sniper, GameObject assault, GameObject shotgun, GameObject pistol,
            Material sniperMat = null, Material assaultMat = null, Material shotgunMat = null, Material pistolMat = null)
        {
            if (sniper != null) dragonSlayerPrefab = sniper;
            if (assault != null) assaultRiflePrefab = assault;
            if (shotgun != null) pumpShotgunPrefab = shotgun;
            if (pistol != null) tacticalPistolPrefab = pistol;
            if (sniperMat != null) dragonSlayerMaterial = sniperMat;
            if (assaultMat != null) assaultRifleMaterial = assaultMat;
            if (shotgunMat != null) pumpShotgunMaterial = shotgunMat;
            if (pistolMat != null) tacticalPistolMaterial = pistolMat;
        }

        public void RestoreMagazine(int count)
        {
            magazineAmmo = Mathf.Clamp(count, 0, GetActiveMagSize());
        }

        private int GetActiveMagSize() => activeGun switch
        {
            FirearmType.AssaultRifle => 24,
            FirearmType.PumpShotgun => 6,
            FirearmType.TacticalPistol => 12,
            _ => MagazineSize
        };

        private static ItemId GetItemForGun(FirearmType t) => t switch
        {
            FirearmType.AssaultRifle => ItemId.AssaultRifle,
            FirearmType.PumpShotgun => ItemId.PumpShotgun,
            FirearmType.TacticalPistol => ItemId.TacticalPistol,
            _ => ItemId.IronRidgeRifle
        };

        private static string GetGunDisplayName(FirearmType t) => t switch
        {
            FirearmType.AssaultRifle => "ASSAULT RIFLE",
            FirearmType.PumpShotgun => "PUMP SHOTGUN",
            FirearmType.TacticalPistol => "TACTICAL PISTOL",
            _ => "DRAGON SLAYER"
        };

        private void Awake()
        {
            inventory = GetComponent<InventorySystem>() ?? GetComponentInParent<InventorySystem>();
            playerController = GetComponent<FirstPersonPlayerController>() ?? GetComponentInParent<FirstPersonPlayerController>();
            meleeController = GetComponentInChildren<SurvivalSwordController>(true);
            playerCamera = GetComponentInChildren<Camera>(true) ?? Camera.main;
            hud = FindAnyObjectByType<GameHUD>();
        }

        public void EquipRifle(bool equip)
        {
            if (equip && !HasRifle) return;
            if (equip && (inventory == null || !inventory.HasItem(GetItemForGun(activeGun))))
            {
                SelectFirstOwnedGun();
            }
            equipped = equip;

            RebuildActiveGunVisual();
            if (rifleVisualRoot != null) rifleVisualRoot.SetActive(equipped);

            if (meleeController == null) meleeController = GetComponentInChildren<SurvivalSwordController>(true);
            meleeController?.SetSuppressedByRifle(equipped);

            if (equipped)
            {
                recoilOffset = 0.12f;
                ProceduralSfx.PlayAtPoint("minigame_tick", transform.position, 0.55f);
            }
            else if (playerCamera != null)
            {
                playerCamera.fieldOfView = 62f;
            }
        }

        private void SelectFirstOwnedGun()
        {
            FirearmType[] order = { FirearmType.DragonSlayerSniper, FirearmType.AssaultRifle, FirearmType.PumpShotgun, FirearmType.TacticalPistol };
            for (int i = 0; i < order.Length; i++)
            {
                if (inventory != null && inventory.HasItem(GetItemForGun(order[i])))
                {
                    activeGun = order[i];
                    return;
                }
            }
        }

        private void CycleOrEquipGun()
        {
            if (!equipped)
            {
                EquipRifle(true);
                return;
            }
            FirearmType[] order = { FirearmType.DragonSlayerSniper, FirearmType.AssaultRifle, FirearmType.PumpShotgun, FirearmType.TacticalPistol };
            int curIdx = System.Array.IndexOf(order, activeGun);
            for (int step = 1; step <= order.Length; step++)
            {
                FirearmType cand = order[(curIdx + step) % order.Length];
                if (inventory != null && inventory.HasItem(GetItemForGun(cand)))
                {
                    if (cand == activeGun) { EquipRifle(false); return; }
                    activeGun = cand;
                    magazineAmmo = Mathf.Min(magazineAmmo, GetActiveMagSize());
                    if (magazineAmmo == 0 && inventory.GetCount(ItemId.RifleAmmo) > 0) FinishReload();
                    EquipRifle(true);
                    return;
                }
            }
            EquipRifle(false);
        }

        private void RebuildActiveGunVisual()
        {
            if (rifleVisualRoot != null)
            {
                Destroy(rifleVisualRoot);
                rifleVisualRoot = null;
            }
            if (muzzlePoint != null)
            {
                Destroy(muzzlePoint.gameObject);
                muzzlePoint = null;
            }
            muzzleFlashLight = null;
            EnsureVisual();
        }

        private void EnsureVisual()
        {
            if (rifleVisualRoot != null) return;
            Transform camTf = playerCamera != null ? playerCamera.transform : transform;
            Transform pivot = camTf.Find("RiflePivot");
            if (pivot == null)
            {
                GameObject pGo = new GameObject("RiflePivot");
                pivot = pGo.transform;
                pivot.SetParent(camTf, false);
                pivot.localPosition = new Vector3(0.24f, -0.22f, 0.44f);
                pivot.localRotation = Quaternion.identity;
            }

            riflePivot = pivot;
            GameObject prefab = LoadActiveGunPrefab();
            if (prefab != null)
            {
                rifleVisualRoot = Instantiate(prefab, riflePivot, false);
                rifleVisualRoot.name = $"LowPolyGun_{activeGun}";
                Collider[] cols = rifleVisualRoot.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) if (cols[i] != null) Destroy(cols[i]);
                ApplyActiveGunTextureAndUrp(rifleVisualRoot);

                Bounds localB = MeasureLocalMeshBounds(rifleVisualRoot);
                // All Low Poly Guns FBXs (sniper1, assault3, shotgun1, pistol1) align their barrel forward along +Z
                rifleVisualRoot.transform.localRotation = Quaternion.identity;

                float lengthAlongForward = Mathf.Max(0.05f, localB.size.z);
                float targetLen = activeGun switch
                {
                    FirearmType.TacticalPistol => 0.28f,
                    FirearmType.PumpShotgun => 0.64f,
                    FirearmType.AssaultRifle => 0.62f,
                    _ => 0.78f
                };
                float scale = targetLen / lengthAlongForward;
                rifleVisualRoot.transform.localScale = Vector3.one * scale;
                rifleVisualRoot.transform.localPosition = -localB.center * scale;

                // Place muzzle point at the forward +Z barrel tip in RiflePivot local space
                GameObject muz = new GameObject("MuzzlePoint");
                muz.transform.SetParent(riflePivot, false);
                float muzY = (localB.max.y - localB.center.y) * 0.28f * scale;
                muz.transform.localPosition = new Vector3(0f, Mathf.Clamp(muzY, 0.01f, 0.08f), targetLen * 0.50f);
                muzzlePoint = muz.transform;
            }
            else
            {
                rifleVisualRoot = SwordMeshFactory.BuildRifleVisualHierarchy(riflePivot, "IronRidgeRifleModel");
                muzzlePoint = rifleVisualRoot.transform.Find("MuzzlePoint");
            }

            GameObject flashGo = new GameObject("MuzzleFlashLight");
            flashGo.transform.SetParent(muzzlePoint != null ? muzzlePoint : rifleVisualRoot.transform, false);
            muzzleFlashLight = flashGo.AddComponent<Light>();
            muzzleFlashLight.type = LightType.Point;
            muzzleFlashLight.color = new Color(1f, 0.72f, 0.28f);
            muzzleFlashLight.range = 9f;
            muzzleFlashLight.intensity = 4.5f;
            muzzleFlashLight.shadows = LightShadows.None;
            muzzleFlashLight.enabled = false;
        }

        private GameObject LoadActiveGunPrefab()
        {
            GameObject p = activeGun switch
            {
                FirearmType.AssaultRifle => assaultRiflePrefab,
                FirearmType.PumpShotgun => pumpShotgunPrefab,
                FirearmType.TacticalPistol => tacticalPistolPrefab,
                _ => dragonSlayerPrefab
            };
#if UNITY_EDITOR
            if (p == null)
            {
                string path = activeGun switch
                {
                    FirearmType.AssaultRifle => "Assets/Low Poly Guns/Models/Guns/assault3/assault3.fbx",
                    FirearmType.PumpShotgun => "Assets/Low Poly Guns/Models/Guns/shotgun1/shotgun1.fbx",
                    FirearmType.TacticalPistol => "Assets/Low Poly Guns/Models/Guns/pistol1/pistol1.fbx",
                    _ => "Assets/Low Poly Guns/Models/Guns/sniper1/sniper1.fbx"
                };
                p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
#endif
            return p;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            cachedZombies = null;
            nextZombieCacheTime = 0f;
            cachedTracerMat = null;
        }

        private static Bounds MeasureLocalMeshBounds(GameObject go)
        {
            MeshFilter[] mfs = go.GetComponentsInChildren<MeshFilter>(true);
            bool any = false;
            Bounds combined = new Bounds(Vector3.zero, Vector3.one * 0.1f);
            for (int i = 0; i < mfs.Length; i++)
            {
                if (mfs[i] == null || mfs[i].sharedMesh == null) continue;
                Bounds mb = mfs[i].sharedMesh.bounds;
                if (!any) { combined = mb; any = true; }
                else combined.Encapsulate(mb);
            }
            return combined;
        }

        private void ApplyActiveGunTextureAndUrp(GameObject go)
        {
            Material targetMat = activeGun switch
            {
                FirearmType.AssaultRifle => assaultRifleMaterial,
                FirearmType.PumpShotgun => pumpShotgunMaterial,
                FirearmType.TacticalPistol => tacticalPistolMaterial,
                _ => dragonSlayerMaterial
            };
#if UNITY_EDITOR
            string gunFolder = activeGun switch
            {
                FirearmType.AssaultRifle => "assault3",
                FirearmType.PumpShotgun => "shotgun1",
                FirearmType.TacticalPistol => "pistol1",
                _ => "sniper1"
            };
            if (targetMat == null)
            {
                targetMat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Low Poly Guns/Models/Guns/{gunFolder}/{gunFolder}.mat");
            }
            Texture2D diffTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Low Poly Guns/Models/Guns/{gunFolder}/{gunFolder}_diffuse.png");
            Texture2D normTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Low Poly Guns/Models/Guns/{gunFolder}/{gunFolder}_normal.png");
#endif
            Shader urp = Shader.Find("Universal Render Pipeline/Lit");
            if (targetMat != null && urp != null)
            {
                Texture existingTex = targetMat.HasProperty("_BaseMap") ? targetMat.GetTexture("_BaseMap") : null;
                if (existingTex == null && targetMat.HasProperty("_MainTex")) existingTex = targetMat.GetTexture("_MainTex");
#if UNITY_EDITOR
                if (existingTex == null) existingTex = diffTex;
#endif
                Texture existingNorm = targetMat.HasProperty("_BumpMap") ? targetMat.GetTexture("_BumpMap") : null;
#if UNITY_EDITOR
                if (existingNorm == null) existingNorm = normTex;
#endif
                targetMat.shader = urp;
                if (existingTex != null && targetMat.HasProperty("_BaseMap")) targetMat.SetTexture("_BaseMap", existingTex);
                if (existingNorm != null && targetMat.HasProperty("_BumpMap")) { targetMat.SetTexture("_BumpMap", existingNorm); targetMat.EnableKeyword("_NORMALMAP"); }
                if (targetMat.HasProperty("_BaseColor")) targetMat.SetColor("_BaseColor", Color.white);
                if (targetMat.HasProperty("_Smoothness")) targetMat.SetFloat("_Smoothness", 0.55f);
            }

            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null) continue;
                if (targetMat != null)
                {
                    Material[] slots = new Material[Mathf.Max(1, rs[i].sharedMaterials.Length)];
                    for (int s = 0; s < slots.Length; s++) slots[s] = targetMat;
                    rs[i].sharedMaterials = slots;
                }
                else
                {
                    EnsureGunUrpMaterials(go);
                }
            }
        }

        private static void EnsureGunUrpMaterials(GameObject go)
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
                }
            }
        }

        private void Update()
        {
            bool allow = GameStateManager.Instance == null || GameStateManager.Instance.IsGameplayInputAllowed;
            if (!allow) return;

            CheckGunCheatCode();

            if (fireTimer > 0f) fireTimer -= Time.deltaTime;
            if (muzzleFlashTimer > 0f)
            {
                muzzleFlashTimer -= Time.deltaTime;
                if (muzzleFlashTimer <= 0f && muzzleFlashLight != null) muzzleFlashLight.enabled = false;
            }

            if (HasRifle && ReadKey(KeyCode.Alpha5))
            {
                CycleOrEquipGun();
            }
            else if (equipped && (ReadKey(KeyCode.Alpha1) || ReadKey(KeyCode.Alpha2) || ReadKey(KeyCode.Alpha3) || ReadKey(KeyCode.Alpha4) || ReadKey(KeyCode.X)))
            {
                EquipRifle(false);
            }

            if (!IsRifleEquipped)
            {
                if (hud != null)
                {
                    DungeonLevelManager dlm = DungeonLevelManager.Instance;
                    if (dlm == null || !dlm.IsPlayerInsideDungeon)
                    {
                        hud.SetTacticalStatus(string.Empty);
                    }
                }
                return;
            }

            if (reloadTimer > 0f)
            {
                reloadTimer -= Time.deltaTime;
                if (reloadTimer <= 0f) FinishReload();
            }
            else if (ReadKey(KeyCode.R) && magazineAmmo < GetActiveMagSize())
            {
                TryStartReload();
            }

            isAiming = ReadAimHeld() && reloadTimer <= 0f;
            if (playerCamera != null)
            {
                float targetFov = isAiming ? (activeGun == FirearmType.DragonSlayerSniper ? 38f : 46f) : 62f;
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, Time.deltaTime * 12f);
            }

            bool wantFire = activeGun == FirearmType.AssaultRifle ? ReadFireHeld() : ReadFirePressed();
            if (Cursor.lockState == CursorLockMode.Locked && reloadTimer <= 0f && fireTimer <= 0f && wantFire)
            {
                TryFireShot();
            }

            AnimateRifle();

            if (hud == null) hud = FindAnyObjectByType<GameHUD>();
            if (hud != null)
            {
                int reserve = inventory != null ? inventory.GetCount(ItemId.RifleAmmo) : 0;
                string reloadStr = reloadTimer > 0f ? " (RELOADING...)" : (magazineAmmo == 0 ? " [R] RELOAD" : "");
                hud.SetTacticalStatus($"{GetGunDisplayName(activeGun)}  {magazineAmmo}/{reserve}{reloadStr}  |  [5] Cycle Gun • [1-4/X] Melee");
            }
        }

        private void TryStartReload()
        {
            int reserve = inventory != null ? inventory.GetCount(ItemId.RifleAmmo) : 0;
            if (reserve <= 0)
            {
                ProceduralSfx.PlayAtPoint("minigame_fail", transform.position, 0.4f);
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Out of Ammo! Craft rounds at Smith Nolant's Bench or buy from Merchant.", 2.4f);
                return;
            }

            reloadTimer = reloadDuration;
            ProceduralSfx.PlayAtPoint("reload", transform.position, 0.72f);
        }

        private void FinishReload()
        {
            int reserve = inventory != null ? inventory.GetCount(ItemId.RifleAmmo) : 0;
            int need = Mathf.Min(GetActiveMagSize() - magazineAmmo, reserve);
            if (need > 0 && inventory != null)
            {
                inventory.RemoveItemAmount(ItemId.RifleAmmo, need);
                magazineAmmo += need;
                ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.65f);
            }
        }

        private void TryFireShot()
        {
            if (magazineAmmo <= 0)
            {
                fireTimer = 0.25f;
                ProceduralSfx.PlayAtPoint("minigame_fail", transform.position, 0.45f);
                TryStartReload();
                return;
            }

            magazineAmmo--;
            fireTimer = activeGun switch
            {
                FirearmType.AssaultRifle => 0.14f,
                FirearmType.PumpShotgun => 0.62f,
                FirearmType.TacticalPistol => 0.20f,
                _ => fireCooldown
            };
            recoilOffset = activeGun == FirearmType.PumpShotgun ? 0.18f : (activeGun == FirearmType.AssaultRifle ? 0.08f : 0.14f);

            if (playerController != null)
            {
                playerController.AddCameraImpulse(activeGun == FirearmType.PumpShotgun ? -3.0f : -1.8f, Random.Range(-0.8f, 0.8f), 0.7f);
            }

            if (muzzleFlashLight != null)
            {
                muzzleFlashLight.enabled = true;
                muzzleFlashTimer = 0.06f;
            }

            Vector3 muzPos = muzzlePoint != null ? muzzlePoint.position : transform.position + transform.forward * 0.8f;
            ProceduralSfx.PlayAtPoint("gunshot", muzPos, 0.92f);
            if (activeGun == FirearmType.PumpShotgun)
            {
                ProceduralVfxFactory.SpawnShotgunMuzzleBlast(muzPos, transform.forward);
            }
            else
            {
                ProceduralVfxFactory.SpawnFireIgnitionFlash(muzPos, 0.48f);
            }
            SpawnShellCasing(muzPos - transform.forward * 0.25f + transform.right * 0.12f);

            AlertAcousticTargets(transform.position, 32f);

            Camera cam = playerCamera != null ? playerCamera : Camera.main;
            if (cam == null) return;

            float shotDmg = activeGun switch
            {
                FirearmType.DragonSlayerSniper => 100f,
                FirearmType.AssaultRifle => 55f,
                FirearmType.PumpShotgun => 28f,
                _ => 40f
            };
            int pellets = activeGun == FirearmType.PumpShotgun ? 5 : 1;
            float spread = activeGun == FirearmType.PumpShotgun ? 0.055f : 0f;

            for (int p = 0; p < pellets; p++)
            {
                Vector3 origin = cam.transform.position;
                Vector3 dir = cam.transform.forward;
                if (spread > 0f)
                {
                    dir = (dir + cam.transform.right * Random.Range(-spread, spread) + cam.transform.up * Random.Range(-spread, spread)).normalized;
                }
                Vector3 endPoint = origin + dir * range;

                if (Physics.Raycast(origin, dir, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Collide))
                {
                    endPoint = hit.point;
                    bool hitHostile = false;

                    ZombieEnemy zombie = hit.collider.GetComponentInParent<ZombieEnemy>();
                    if (zombie != null && !zombie.IsDead)
                    {
                        bool headshot = hit.point.y >= zombie.transform.position.y + 1.38f;
                        zombie.TakeHit(headshot ? shotDmg * 1.45f : shotDmg, origin, isHeavyFinisher: headshot);
                        hitHostile = true;
                        if (hud != null) hud.TriggerHitmarker(isKill: zombie.IsDead || headshot);
                    }

                    WildAnimalAI animal = !hitHostile ? hit.collider.GetComponentInParent<WildAnimalAI>() : null;
                    if (animal != null && !animal.IsDead && !animal.IsTamed)
                    {
                        animal.TakeHit(shotDmg, origin);
                        hitHostile = true;
                        if (hud != null) hud.TriggerHitmarker(isKill: animal.IsDead);
                    }

                    DragonController dragon = !hitHostile ? hit.collider.GetComponentInParent<DragonController>() : null;
                    if (dragon != null)
                    {
                        dragon.TakeRifleDamage(shotDmg, origin, fromDragonSlayerGun: HasRifle);
                        hitHostile = true;
                        if (hud != null) hud.TriggerHitmarker(isKill: dragon.IsDefeated);
                    }

                    WoodenCrateInteractable crate = hit.collider.GetComponentInParent<WoodenCrateInteractable>();
                    if (crate != null)
                    {
                        PlayerInteractor interactor = GetComponent<PlayerInteractor>() ?? GetComponentInParent<PlayerInteractor>();
                        crate.TakeWeaponDamage(2, interactor);
                        ProceduralVfxFactory.SpawnWoodDustBurst(hit.point);
                    }
                    else
                    {
                        AncientTreasureChest chest = hit.collider.GetComponentInParent<AncientTreasureChest>();
                        if (chest != null)
                        {
                            PlayerInteractor interactor = GetComponent<PlayerInteractor>() ?? GetComponentInParent<PlayerInteractor>();
                            chest.ApplyChestDamage(2, interactor);
                        }
                        else if (!hitHostile)
                        {
                            bool metallicHit = hit.collider.name.Contains("Ore") || hit.collider.name.Contains("Metal") || hit.collider.name.Contains("Vault");
                            ProceduralVfxFactory.SpawnRifleImpactBurst(hit.point, metallicHit);
                        }
                    }
                }

                SpawnBulletTracer(muzPos, endPoint);
            }
        }

        private static void AlertAcousticTargets(Vector3 noiseOrigin, float radius)
        {
            DragonAwarenessSystem dragonAwareness = FindAnyObjectByType<DragonAwarenessSystem>();
            dragonAwareness?.ReportNoise(noiseOrigin, 0.42f);

            if (cachedZombies == null || Time.unscaledTime >= nextZombieCacheTime)
            {
                nextZombieCacheTime = Time.unscaledTime + 2.0f;
                cachedZombies = FindObjectsByType<ZombieEnemy>();
            }
            float sqR = radius * radius;
            for (int i = 0; i < cachedZombies.Length; i++)
            {
                ZombieEnemy z = cachedZombies[i];
                if (z != null && !z.IsDead && (z.transform.position - noiseOrigin).sqrMagnitude <= sqR)
                {
                    z.SendMessage("AlertToNoise", noiseOrigin, SendMessageOptions.DontRequireReceiver);
                }
            }
        }

        private void AnimateRifle()
        {
            if (riflePivot == null) return;
            recoilOffset = Mathf.MoveTowards(recoilOffset, 0f, Time.deltaTime * 0.9f);

            Vector3 targetPos = isAiming
                ? new Vector3(0.0f, -0.115f, 0.36f - recoilOffset)
                : new Vector3(0.24f, -0.22f, 0.44f - recoilOffset);
            float reloadPitch = reloadTimer > 0f ? 28f * Mathf.Sin((1f - reloadTimer / reloadDuration) * Mathf.PI) : 0f;
            Quaternion targetRot = Quaternion.Euler(-recoilOffset * 48f + reloadPitch, 0f, reloadTimer > 0f ? -18f : 0f);

            riflePivot.localPosition = Vector3.Lerp(riflePivot.localPosition, targetPos, Time.deltaTime * 16f);
            riflePivot.localRotation = Quaternion.Slerp(riflePivot.localRotation, targetRot, Time.deltaTime * 14f);
        }

        private static void SpawnShellCasing(Vector3 pos)
        {
            GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shell.name = "BrassShellCasing";
            Collider c = shell.GetComponent<Collider>();
            if (c != null) Destroy(c);
            shell.transform.position = pos;
            shell.transform.localScale = new Vector3(0.014f, 0.025f, 0.014f);
            Renderer r = shell.GetComponent<Renderer>();
            if (r != null) r.material.color = new Color(0.88f, 0.68f, 0.22f);
            Rigidbody rb = shell.AddComponent<Rigidbody>();
            rb.AddForce((Camera.main != null ? Camera.main.transform.right : Vector3.right) * 2.2f + Vector3.up * 1.5f, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 12f, ForceMode.Impulse);
            Destroy(shell, 2.2f);
        }

        private static void SpawnBulletTracer(Vector3 start, Vector3 end)
        {
            GameObject go = new GameObject("BulletTracer");
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.startWidth = 0.024f;
            lr.endWidth = 0.008f;
            if (cachedTracerMat == null)
            {
                Shader s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                cachedTracerMat = new Material(s);
            }
            lr.sharedMaterial = cachedTracerMat;
            lr.startColor = new Color(1f, 0.88f, 0.45f, 0.9f);
            lr.endColor = new Color(1f, 0.45f, 0.15f, 0.2f);
            Destroy(go, 0.07f);
        }

        private static bool ReadFirePressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
#endif
            return Input.GetMouseButtonDown(0);
        }

        private static bool ReadFireHeld()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.isPressed) return true;
#endif
            return Input.GetMouseButton(0);
        }

        private static bool ReadAimHeld()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.rightButton.isPressed) return true;
#endif
            return Input.GetMouseButton(1);
        }

        private static bool ReadKey(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (key == KeyCode.R && Keyboard.current.rKey.wasPressedThisFrame) return true;
                if (key == KeyCode.X && Keyboard.current.xKey.wasPressedThisFrame) return true;
                if (key == KeyCode.Alpha1 && Keyboard.current.digit1Key.wasPressedThisFrame) return true;
                if (key == KeyCode.Alpha2 && Keyboard.current.digit2Key.wasPressedThisFrame) return true;
                if (key == KeyCode.Alpha3 && Keyboard.current.digit3Key.wasPressedThisFrame) return true;
                if (key == KeyCode.Alpha4 && Keyboard.current.digit4Key.wasPressedThisFrame) return true;
                if (key == KeyCode.Alpha5 && Keyboard.current.digit5Key.wasPressedThisFrame) return true;
            }
#endif
            return Input.GetKeyDown(key);
        }

        private void CheckGunCheatCode()
        {
            if (gunCheatStep > 0)
            {
                gunCheatResetTimer -= Time.deltaTime;
                if (gunCheatResetTimer <= 0f) gunCheatStep = 0;
            }

            bool gPressed = Input.GetKeyDown(KeyCode.G);
            bool uPressed = Input.GetKeyDown(KeyCode.U);
            bool nPressed = Input.GetKeyDown(KeyCode.N);
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.gKey.wasPressedThisFrame) gPressed = true;
                if (Keyboard.current.uKey.wasPressedThisFrame) uPressed = true;
                if (Keyboard.current.nKey.wasPressedThisFrame) nPressed = true;
            }
#endif
            if (gPressed)
            {
                gunCheatStep = 1;
                gunCheatResetTimer = 2.0f;
            }
            else if (uPressed && gunCheatStep == 1)
            {
                gunCheatStep = 2;
                gunCheatResetTimer = 2.0f;
            }
            else if (nPressed && gunCheatStep == 2)
            {
                gunCheatStep = 0;
                ActivateGunCheat();
            }
        }

        private void ActivateGunCheat()
        {
            if (inventory == null) inventory = GetComponent<InventorySystem>() ?? GetComponentInParent<InventorySystem>();
            if (inventory == null) return;

            if (!inventory.HasItem(ItemId.IronRidgeRifle)) inventory.AddItem(ItemId.IronRidgeRifle);
            if (!inventory.HasItem(ItemId.AssaultRifle)) inventory.AddItem(ItemId.AssaultRifle);
            if (!inventory.HasItem(ItemId.PumpShotgun)) inventory.AddItem(ItemId.PumpShotgun);
            if (!inventory.HasItem(ItemId.TacticalPistol)) inventory.AddItem(ItemId.TacticalPistol);
            inventory.AddItemAmount(ItemId.RifleAmmo, 36);

            activeGun = FirearmType.DragonSlayerSniper;
            RestoreMagazine(GetActiveMagSize());
            EquipRifle(true);

            ProceduralSfx.PlayAtPoint("upgrade", transform.position, 0.85f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 1.1f, new Color(1f, 0.86f, 0.28f, 1f));
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                "CHEAT ACTIVATED [GUN]: Unlocked All 4 Firearms + 36 Ammo! Press [5] to Cycle Guns!", 4.0f);
        }
    }
}
