using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Buildable & interactive Blast Iron Furnace on Iron Ridge Quarry Island.
    /// Phase 1: Build with Wood + Iron Ore (affordance ghost highlight).
    /// Phase 2: Smelt 2 Iron Ore + 1 Wood -> 2 Iron Ingots (also cooks Raw Fish/Meat!).
    /// </summary>
    public class IronFurnaceStation : MonoBehaviour, IInteractable
    {
        [Header("Build Recipe")]
        [SerializeField] private bool startBuilt = true;
        [SerializeField] private int buildWoodCost = 3;
        [SerializeField] private int buildOreCost = 2;

        [Header("Visuals")]
        [SerializeField] private GameObject ghostRoot;
        [SerializeField] private GameObject builtRoot;
        [SerializeField] private GameObject furnaceFireRoot;
        [SerializeField] private Light furnaceLight;

        private bool isBuilt;
        private bool isSmelting;
        private float smeltElapsed;
        private const float SmeltDuration = 1.5f;
        private int pendingIngots;
        private Renderer[] ghostRenderers;
        private MaterialPropertyBlock propertyBlock;
        private float baseLightIntensity = 3.2f;
        private InventorySystem cachedInv;
        private ObjectiveTracker cachedTracker;
        private float nextCacheTime;

        public bool IsBuilt => isBuilt;
        public bool IsSmelting => isSmelting;

        public string InteractionPrompt
        {
            get
            {
                if (!isBuilt)
                {
                    return $"Build Iron Furnace (Needs {buildWoodCost} Wood & {buildOreCost} Iron Ore) [E]";
                }

                if (isSmelting)
                {
                    int pct = Mathf.Clamp(Mathf.RoundToInt((smeltElapsed / SmeltDuration) * 100f), 0, 99);
                    return $"Smelting Molten Iron Cores... {pct}%";
                }

                if (pendingIngots > 0)
                {
                    return $"Collect {pendingIngots} Molten Iron Ingots from Pour Tray [E]";
                }

                RefreshCached();
                InventorySystem inv = cachedInv;
                if (inv != null && inv.HasItem(ItemId.IronCoreOre, 2) && inv.HasItem(ItemId.Wood, 1))
                {
                    return "Insert 2 Iron Ore Cores + 1 Wood -> Smelt +3 Iron Ingots [E]";
                }

                if (inv != null && inv.HasItem(ItemId.IronOre, 2) && inv.HasItem(ItemId.Wood, 1))
                {
                    return "Insert 2 Iron Ore + 1 Wood -> Smelt +2 Iron Ingots [E]";
                }

                if (inv != null && (inv.HasItem(ItemId.IronCoreOre, 2) || inv.HasItem(ItemId.IronOre, 2)))
                {
                    return "Furnace Needs 1 Wood Fuel to Smelt Ore Cores! (Chop palms [Click])";
                }

                if (inv != null && (inv.HasItem(ItemId.RawFish) || inv.HasItem(ItemId.RawMeat)))
                {
                    return "Roast Raw Fish / Meat in Furnace [E]";
                }

                return "Iron Blast Furnace Ready (Mine 2 Iron Ore Cores + 1 Wood Fuel)";
            }
        }

        private void RefreshCached()
        {
            if (Time.unscaledTime < nextCacheTime && cachedInv != null) return;
            nextCacheTime = Time.unscaledTime + 0.6f;
            cachedInv = FindAnyObjectByType<InventorySystem>();
            cachedTracker = FindAnyObjectByType<ObjectiveTracker>();
        }

        public void Configure(GameObject ghost, GameObject built, GameObject fireVfx, Light lightRef, bool builtByDefault = true)
        {
            startBuilt = builtByDefault;
            isBuilt = startBuilt;
            ghostRoot = ghost;
            builtRoot = built;
            furnaceFireRoot = fireVfx;
            furnaceLight = lightRef;
            if (ghostRoot != null)
            {
                ghostRoot.SetActive(!isBuilt);
                ghostRenderers = ghostRoot.GetComponentsInChildren<Renderer>(true);
            }

            if (builtRoot != null) builtRoot.SetActive(isBuilt);
            if (furnaceFireRoot != null) furnaceFireRoot.SetActive(isBuilt);
            if (furnaceLight != null)
            {
                baseLightIntensity = Mathf.Max(2.2f, furnaceLight.intensity);
                furnaceLight.enabled = isBuilt;
            }
        }

        private void Awake()
        {
            isBuilt = startBuilt;
            if (ghostRoot == null) ghostRoot = transform.Find("FurnaceGhost")?.gameObject;
            if (builtRoot == null) builtRoot = transform.Find("FurnaceBuilt")?.gameObject;
            if (furnaceFireRoot == null && builtRoot != null) furnaceFireRoot = builtRoot.transform.Find("FurnaceFire")?.gameObject;
            if (furnaceLight == null) furnaceLight = GetComponentInChildren<Light>(true);

            if (ghostRoot != null)
            {
                ghostRoot.SetActive(!isBuilt);
                ghostRenderers = ghostRoot.GetComponentsInChildren<Renderer>(true);
            }
            if (builtRoot != null) builtRoot.SetActive(isBuilt);
            if (furnaceFireRoot != null) furnaceFireRoot.SetActive(isBuilt);
            if (furnaceLight != null)
            {
                baseLightIntensity = Mathf.Max(2.2f, furnaceLight.intensity);
                furnaceLight.enabled = isBuilt;
            }
        }

        private void Update()
        {
            if (!isBuilt)
            {
                UpdateGhostTint();
                return;
            }

            if (furnaceLight != null && furnaceLight.enabled)
            {
                float flicker = Mathf.PerlinNoise(Time.time * 8.5f, 3.1f);
                float heatBoost = isSmelting ? (1.45f + (smeltElapsed / SmeltDuration) * 0.85f) : 1.0f;
                furnaceLight.intensity = baseLightIntensity * heatBoost * Mathf.Lerp(0.82f, 1.24f, flicker);
            }
        }

        private void UpdateGhostTint()
        {
            if (ghostRenderers == null || ghostRenderers.Length == 0) return;
            RefreshCached();
            InventorySystem inv = cachedInv;
            bool canAfford = inv != null && inv.HasItem(ItemId.Wood, buildWoodCost) && inv.HasItem(ItemId.IronOre, buildOreCost);
            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
            float pulse = 0.25f + 0.45f * Mathf.Sin(Time.time * 3.0f);
            Color tint = canAfford ? new Color(0.25f, 0.95f, 0.55f) : new Color(0.95f, 0.35f, 0.18f);

            for (int i = 0; i < ghostRenderers.Length; i++)
            {
                Renderer r = ghostRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_BaseColor", Color.Lerp(new Color(0.55f, 0.52f, 0.50f), tint, 0.45f));
                propertyBlock.SetColor("_EmissionColor", tint * pulse);
                r.SetPropertyBlock(propertyBlock);
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => interactor != null && interactor.Inventory != null && !isSmelting;

        public void Interact(PlayerInteractor interactor)
        {
            if (interactor == null || interactor.Inventory == null || isSmelting) return;
            InventorySystem inv = interactor.Inventory;
            RefreshCached();
            ObjectiveTracker tracker = cachedTracker;

            if (!isBuilt)
            {
                if (!inv.HasItem(ItemId.Wood, buildWoodCost) || !inv.HasItem(ItemId.IronOre, buildOreCost))
                {
                    tracker?.ShowTransientMessage(
                        $"Need {buildWoodCost} Wood & {buildOreCost} Iron Ore! Mine Iron Ore veins nearby [Click / E].", 3.0f);
                    return;
                }

                inv.RemoveItemAmount(ItemId.Wood, buildWoodCost);
                inv.RemoveItemAmount(ItemId.IronOre, buildOreCost);
                isBuilt = true;
                if (ghostRoot != null) ghostRoot.SetActive(false);
                if (builtRoot != null) builtRoot.SetActive(true);
                if (furnaceFireRoot != null) furnaceFireRoot.SetActive(true);
                if (furnaceLight != null) furnaceLight.enabled = true;

                ProceduralSfx.PlayAtPoint("build", transform.position, 0.85f);
                ProceduralVfxFactory.SpawnFireIgnitionFlash(transform.position + Vector3.up * 0.9f, 1.35f);
                ProceduralVfxFactory.SpawnWoodDustBurst(transform.position + Vector3.up * 0.6f);
                FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-0.85f, 0f, 0.45f);
                tracker?.NotifyStructureBuilt("Iron Blast Furnace");
                tracker?.ShowTransientMessage("Iron Furnace built! Load Iron Ore Cores + 1 Wood [E] to smelt Iron Ingots!", 3.2f);
                return;
            }

            if (pendingIngots > 0)
            {
                int harvested = pendingIngots;
                pendingIngots = 0;
                inv.AddItemAmount(ItemId.IronIngot, harvested);
                ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.78f);
                ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 0.9f, new Color(1f, 0.72f, 0.25f, 1f));
                tracker?.NotifyIngotSmelted(harvested);
                tracker?.ShowTransientMessage($"Collected +{harvested} Iron Ingots! Forge the Iron Ridge Dragon Slayer at Smith Nolant's Bench!", 3.4f);
                return;
            }

            bool hasCoreSmelt = inv.HasItem(ItemId.IronCoreOre, 2);
            bool hasStandardSmelt = inv.HasItem(ItemId.IronOre, 2);
            if (hasCoreSmelt || hasStandardSmelt)
            {
                if (!inv.HasItem(ItemId.Wood, 1))
                {
                    tracker?.ShowTransientMessage("Furnace needs 1 Wood fuel to ignite smelting! Chop a palm tree [Click].", 2.8f);
                    return;
                }

                inv.RemoveItemAmount(ItemId.Wood, 1);
                if (hasCoreSmelt) inv.RemoveItemAmount(ItemId.IronCoreOre, 2);
                else inv.RemoveItemAmount(ItemId.IronOre, 2);

                int yieldIngots = hasCoreSmelt ? 3 : 2;
                StartCoroutine(SmeltCycleRoutine(yieldIngots, interactor));
                return;
            }

            int rawF = inv.GetCount(ItemId.RawFish);
            int rawM = inv.GetCount(ItemId.RawMeat);
            if (rawF > 0 || rawM > 0)
            {
                if (rawF > 0) { inv.RemoveItemAmount(ItemId.RawFish, rawF); inv.AddItemAmount(ItemId.CookedFish, rawF); }
                if (rawM > 0) { inv.RemoveItemAmount(ItemId.RawMeat, rawM); inv.AddItemAmount(ItemId.CookedMeat, rawM); }
                ProceduralSfx.PlayAtPoint("heal", transform.position, 0.65f);
                ProceduralVfxFactory.SpawnFireIgnitionFlash(transform.position + Vector3.up * 0.95f, 1.0f);
                tracker?.ShowTransientMessage("Roasted all carried Raw Fish & Meat! Press [K] to eat (+HP).", 2.8f);
                return;
            }

            tracker?.ShowTransientMessage("Mine 2 Iron Ore Cores (or Iron Ore) + bring 1 Wood fuel to smelt Iron Ingots!", 2.8f);
        }

        private System.Collections.IEnumerator SmeltCycleRoutine(int yieldIngots, PlayerInteractor interactor)
        {
            isSmelting = true;
            smeltElapsed = 0f;
            if (furnaceFireRoot != null) furnaceFireRoot.SetActive(true);
            if (furnaceLight != null) furnaceLight.enabled = true;

            ProceduralSfx.PlayAtPoint("fire", transform.position, 0.85f);
            ProceduralVfxFactory.SpawnFireIgnitionFlash(transform.position + Vector3.up * 1.1f, 1.45f);
            cachedTracker?.ShowTransientMessage("Smelting Iron Cores... Heating crucible to molten state!", 2.5f);

            float nextFxTick = 0.45f;
            while (smeltElapsed < SmeltDuration)
            {
                smeltElapsed += Time.deltaTime;
                if (smeltElapsed >= nextFxTick)
                {
                    nextFxTick += 0.55f;
                    ProceduralVfxFactory.SpawnMiningSparks(transform.position + Vector3.up * 1.15f, new Color(1f, 0.52f, 0.14f, 1f));
                    ProceduralSfx.PlayAtPoint("anvil", transform.position, 0.48f);
                }
                yield return null;
            }

            isSmelting = false;
            smeltElapsed = 0f;

            // Molten Metal Pour Burst!
            ProceduralSfx.PlayAtPoint("anvil", transform.position, 0.92f);
            ProceduralVfxFactory.SpawnFireIgnitionFlash(transform.position + Vector3.up * 1.1f, 1.65f);
            ProceduralVfxFactory.SpawnSwordImpactBurst(transform.position + Vector3.up * 1.25f);
            FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-0.65f, 0f, 0.35f);

            if (interactor != null && interactor.Inventory != null &&
                Vector3.Distance(interactor.transform.position, transform.position) <= 6.5f)
            {
                interactor.Inventory.AddItemAmount(ItemId.IronIngot, yieldIngots);
                cachedTracker?.NotifyIngotSmelted(yieldIngots);
                cachedTracker?.ShowTransientMessage(
                    $"Poured +{yieldIngots} Iron Ingots! Forge the IRON RIDGE DRAGON SLAYER at Smith Nolant's Bench!", 3.6f);
            }
            else
            {
                pendingIngots += yieldIngots;
                cachedTracker?.ShowTransientMessage($"Furnace Pour Complete! Collect {pendingIngots} Iron Ingots [E].", 3.4f);
            }
        }
    }
}
