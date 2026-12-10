using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Controls the interactive 3D Fishing Rod from Boats - PolyPack ("Fishing_Rod.prefab").
    /// Automatically casts visibly during Pier FishingSpot interactions [E], and can also be cast
    /// anywhere from shore docks or aboard the Fisher Boat using [F] when over/facing water!
    /// </summary>
    public class FishingRodController : MonoBehaviour
    {
        public const string DefaultFishingRodPrefabPath =
            "Assets/Art/Environment/BoatsPolyPack/Alstra Infinite/Boats LowPoly/Models/1.2 Version/Fishing_Rod.fbx";

        [SerializeField] private GameObject fishingRodPrefab;

        private FirstPersonPlayerController playerController;
        private SurvivalSwordController meleeController;
        private FirearmController firearmController;
        private InventorySystem inventory;
        private Camera playerCamera;

        private Transform rodPivot;
        private GameObject rodVisualRoot;
        private Transform rodTipPoint;
        private LineRenderer lineRenderer;
        private GameObject activeBobber;

        private bool isCasting;
        private float castTimer;
        private float castDuration = 1.85f;
        private Vector3 bobberWorldTarget;
        private float cooldownTimer;
        private float nextRippleTime;

        public bool IsCasting => isCasting;

        public void SetRodPrefab(GameObject prefab)
        {
            if (prefab != null) fishingRodPrefab = prefab;
        }

        private void Awake()
        {
            playerController = GetComponent<FirstPersonPlayerController>() ?? GetComponentInParent<FirstPersonPlayerController>();
            meleeController = GetComponentInChildren<SurvivalSwordController>(true);
            firearmController = GetComponent<FirearmController>() ?? GetComponentInParent<FirearmController>();
            inventory = GetComponent<InventorySystem>() ?? GetComponentInParent<InventorySystem>();
            playerCamera = GetComponentInChildren<Camera>(true) ?? Camera.main;
        }

        private void Update()
        {
            if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

            bool allow = GameStateManager.Instance == null || GameStateManager.Instance.IsGameplayInputAllowed;
            if (!allow) return;

            if (!isCasting && cooldownTimer <= 0f && ReadCastKeyPressed())
            {
                TryFreeCastFishing();
            }

            if (isCasting)
            {
                castTimer += Time.deltaTime;
                float norm = Mathf.Clamp01(castTimer / Mathf.Max(0.25f, castDuration));
                AnimateCastingRod(norm);
                UpdateFishingLineAndBobber(norm);
            }
        }

        public void PlaySpotCastAnimation(Vector3 waterTargetWorld, float duration)
        {
            if (isCasting) return;
            StartCoroutine(SpotCastVisualRoutine(waterTargetWorld, duration));
        }

        private IEnumerator SpotCastVisualRoutine(Vector3 waterTargetWorld, float duration)
        {
            BeginCastVisual(waterTargetWorld, duration);
            while (castTimer < castDuration)
            {
                yield return null;
            }
            EndCastVisual();
        }

        private void TryFreeCastFishing()
        {
            if (playerController == null || playerController.IsDead || playerController.IsInHorse) return;
            PlayerInteractor interactor = GetComponentInChildren<PlayerInteractor>(true);
            if (interactor != null && interactor.HasTarget) return; // Don't steal [F] if looking directly at an animal/interactable

            bool onFisherBoat = IsAboardBoat();
            Camera cam = playerCamera != null ? playerCamera : Camera.main;
            Vector3 fwd = cam != null ? new Vector3(cam.transform.forward.x, 0f, cam.transform.forward.z).normalized : transform.forward;
            if (fwd.sqrMagnitude < 0.01f) fwd = transform.forward;

            Vector3 samplePos = transform.position + fwd * 7.5f;
            Terrain t = Terrain.activeTerrain;
            float groundY = t != null ? (t.SampleHeight(samplePos) + t.transform.position.y) : 1.0f;

            // Valid cast if aboard a boat OR casting out over water surface (groundY <= 0.15m)
            if (!onFisherBoat && groundY > 0.22f) return;

            Vector3 waterTarget = new Vector3(samplePos.x, 0.02f, samplePos.z);
            StartCoroutine(FreeCastRoutine(waterTarget, onFisherBoat));
        }

        private IEnumerator FreeCastRoutine(Vector3 waterTarget, bool onBoat)
        {
            BeginCastVisual(waterTarget, onBoat ? 1.55f : 1.85f);
            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            tracker?.ShowTransientMessage(onBoat ? "Casting Boats-PolyPack Rod from Vessel..." : "Casting Fishing Line into Bay...", 1.5f);

            while (castTimer < castDuration)
            {
                yield return null;
            }

            EndCastVisual();

            if (inventory != null)
            {
                int fishCount = onBoat ? (Random.value < 0.45f ? 3 : 2) : (Random.value < 0.35f ? 2 : 1);
                inventory.AddItemAmount(ItemId.RawFish, fishCount);

                int bonusCoins = 0;
                if (Random.value < (onBoat ? 0.45f : 0.25f))
                {
                    bonusCoins = Random.Range(8, 22);
                    inventory.AddItemAmount(ItemId.Coin, bonusCoins);
                }

                ProceduralSfx.PlayAtPoint("pickup", waterTarget, 0.78f);
                ProceduralVfxFactory.SpawnWaterSplash(waterTarget, 1.45f);
                ProceduralVfxFactory.SpawnPickupSparkle(waterTarget + Vector3.up * 0.45f, new Color(0.28f, 0.92f, 1f, 0.95f));
                tracker?.NotifyFishCaught(fishCount);
                string extra = bonusCoins > 0 ? $" + {bonusCoins} Sunken Coins!" : "!";
                tracker?.ShowTransientMessage($"Reeled in +{fishCount} Raw Fish{extra} Cook on Fire/Furnace or Sell to Merchant!", 3.2f);
            }

            cooldownTimer = 1.25f;
        }

        private void BeginCastVisual(Vector3 waterTarget, float duration)
        {
            EnsureRodVisual();
            isCasting = true;
            castTimer = 0f;
            castDuration = Mathf.Max(0.4f, duration);
            bobberWorldTarget = waterTarget;
            nextRippleTime = 0f;

            if (meleeController == null) meleeController = GetComponentInChildren<SurvivalSwordController>(true);
            if (firearmController == null) firearmController = GetComponent<FirearmController>();
            meleeController?.SetSuppressedByRifle(true);
            if (firearmController != null && firearmController.IsRifleEquipped) firearmController.EquipRifle(false);

            if (rodVisualRoot != null) rodVisualRoot.SetActive(true);
            if (lineRenderer != null) lineRenderer.enabled = true;

            EnsureActiveBobber();
            if (activeBobber != null)
            {
                activeBobber.SetActive(true);
                activeBobber.transform.position = waterTarget;
            }

            ProceduralSfx.PlayAtPoint("sword_swing", transform.position, 0.65f);
            ProceduralSfx.PlayAtPoint("splash", waterTarget, 0.62f);
            ProceduralVfxFactory.SpawnWaterSplash(waterTarget, 0.85f);
        }

        private void EndCastVisual()
        {
            isCasting = false;
            if (rodVisualRoot != null) rodVisualRoot.SetActive(false);
            if (lineRenderer != null) lineRenderer.enabled = false;
            if (activeBobber != null) activeBobber.SetActive(false);

            if (firearmController == null || !firearmController.IsRifleEquipped)
            {
                meleeController?.SetSuppressedByRifle(false);
            }
        }

        private void AnimateCastingRod(float norm)
        {
            if (rodPivot == null) return;
            float flick = norm < 0.18f
                ? Mathf.Lerp(-45f, 34f, norm / 0.18f)
                : (norm > 0.72f ? Mathf.Lerp(12f, -22f, (norm - 0.72f) / 0.28f) : 12f + Mathf.Sin(norm * 24f) * 3.5f);
            rodPivot.localPosition = new Vector3(0.28f, -0.22f, 0.42f);
            rodPivot.localRotation = Quaternion.Euler(flick, -6f, -4f);
        }

        private void UpdateFishingLineAndBobber(float norm)
        {
            Vector3 bobPos = bobberWorldTarget;
            float dip = (norm > 0.62f && norm < 0.88f) ? -0.14f + Mathf.Sin(castTimer * 28f) * 0.08f : Mathf.Sin(castTimer * 4f) * 0.04f;
            bobPos.y = bobberWorldTarget.y + dip;

            if (activeBobber != null) activeBobber.transform.position = bobPos;

            if (lineRenderer != null && rodTipPoint != null)
            {
                Vector3 p0 = rodTipPoint.position;
                Vector3 mid = Vector3.Lerp(p0, bobPos, 0.52f) + Vector3.down * Mathf.Lerp(0.45f, 0.05f, norm > 0.62f ? 1f : 0f);
                lineRenderer.positionCount = 3;
                lineRenderer.SetPosition(0, p0);
                lineRenderer.SetPosition(1, mid);
                lineRenderer.SetPosition(2, bobPos);
            }

            if (castTimer >= nextRippleTime)
            {
                nextRippleTime = castTimer + 0.42f;
                ProceduralVfxFactory.SpawnBobberRippleRing(bobberWorldTarget);
            }
        }

        private bool IsAboardBoat()
        {
            return playerController != null && playerController.IsInBoat;
        }

        private void EnsureRodVisual()
        {
            if (rodVisualRoot != null) return;
            Transform camTf = playerCamera != null ? playerCamera.transform : transform;
            Transform pivot = camTf.Find("FishingRodPivot");
            if (pivot == null)
            {
                GameObject pGo = new GameObject("FishingRodPivot");
                pivot = pGo.transform;
                pivot.SetParent(camTf, false);
                pivot.localPosition = new Vector3(0.28f, -0.22f, 0.42f);
            }
            rodPivot = pivot;

            if (fishingRodPrefab == null)
            {
#if UNITY_EDITOR
                fishingRodPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultFishingRodPrefabPath);
#endif
            }

            if (fishingRodPrefab != null)
            {
                rodVisualRoot = Instantiate(fishingRodPrefab, rodPivot, false);
                rodVisualRoot.name = "BoatsPolyPack_FishingRod";
                Collider[] cols = rodVisualRoot.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) if (cols[i] != null) Destroy(cols[i]);
                EnsureUrpMaterialsSafe(rodVisualRoot);

                // Normalize BoatsPolyPack Fishing_Rod orientation & length (~1.45m pointing forward-up)
                Bounds b = MeasureBoundsSafe(rodVisualRoot);
                float maxAxis = Mathf.Max(0.05f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
                float scale = 1.45f / maxAxis;
                rodVisualRoot.transform.localScale = Vector3.one * scale;
                if (b.size.x >= b.size.z && b.size.x >= b.size.y)
                {
                    rodVisualRoot.transform.localRotation = Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(48f, 0f, 0f);
                }
                else if (b.size.y > b.size.z)
                {
                    rodVisualRoot.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);
                }
                else
                {
                    rodVisualRoot.transform.localRotation = Quaternion.Euler(-38f, 0f, 0f);
                }
            }
            else
            {
                rodVisualRoot = new GameObject("ProceduralFishingRod");
                rodVisualRoot.transform.SetParent(rodPivot, false);
                GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.transform.SetParent(rodVisualRoot.transform, false);
                pole.transform.localPosition = new Vector3(0f, 0.38f, 0.52f);
                pole.transform.localRotation = Quaternion.Euler(56f, 0f, 0f);
                pole.transform.localScale = new Vector3(0.025f, 0.72f, 0.025f);
                Destroy(pole.GetComponent<Collider>());
            }

            GameObject tip = new GameObject("RodTipPoint");
            tip.transform.SetParent(rodPivot, false);
            tip.transform.localPosition = new Vector3(0f, 0.76f, 1.08f);
            rodTipPoint = tip.transform;

            GameObject lrGo = new GameObject("FishingLineRenderer");
            lrGo.transform.SetParent(rodPivot, false);
            lineRenderer = lrGo.AddComponent<LineRenderer>();
            lineRenderer.startWidth = 0.012f;
            lineRenderer.endWidth = 0.008f;
            Shader s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            lineRenderer.material = new Material(s);
            lineRenderer.startColor = new Color(0.86f, 0.96f, 1f, 0.92f);
            lineRenderer.endColor = new Color(0.45f, 0.88f, 1f, 0.85f);
            lineRenderer.enabled = false;

            rodVisualRoot.SetActive(false);
        }

        private void EnsureActiveBobber()
        {
            if (activeBobber != null) return;
            activeBobber = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            activeBobber.name = "ActiveCastBobber";
            Destroy(activeBobber.GetComponent<Collider>());
            activeBobber.transform.localScale = new Vector3(0.22f, 0.26f, 0.22f);
            Renderer r = activeBobber.GetComponent<Renderer>();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material bm = new Material(lit);
            bm.color = new Color(1f, 0.28f, 0.14f);
            if (bm.HasProperty("_EmissionColor")) { bm.EnableKeyword("_EMISSION"); bm.SetColor("_EmissionColor", new Color(1f, 0.35f, 0.12f) * 1.4f); }
            r.sharedMaterial = bm;
            activeBobber.SetActive(false);
        }

        private static Bounds MeasureBoundsSafe(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) if (rs[i] != null) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private static void EnsureUrpMaterialsSafe(GameObject go)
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
                    mat.shader = urp;
                    if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                }
            }
        }

        private static bool ReadCastKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) return true;
#endif
            return Input.GetKeyDown(KeyCode.F);
        }
    }
}
