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
        private Renderer[] ghostRenderers;
        private MaterialPropertyBlock propertyBlock;
        private float baseLightIntensity = 3.2f;

        public bool IsBuilt => isBuilt;

        public string InteractionPrompt
        {
            get
            {
                if (!isBuilt)
                {
                    return $"Build Iron Furnace (Needs {buildWoodCost} Wood & {buildOreCost} Iron Ore) [E]";
                }

                InventorySystem inv = FindAnyObjectByType<InventorySystem>();
                if (inv != null && inv.HasItem(ItemId.IronOre, 2))
                {
                    return "Smelt 2 Iron Ore → +2 Iron Ingots [E]";
                }

                if (inv != null && (inv.HasItem(ItemId.RawFish) || inv.HasItem(ItemId.RawMeat)))
                {
                    return "Roast Raw Fish / Meat in Furnace [E]";
                }

                return "Iron Blast Furnace Ready (Mine 2 Iron Ore to Smelt Ingots)";
            }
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
                furnaceLight.intensity = baseLightIntensity * Mathf.Lerp(0.82f, 1.24f, flicker);
            }
        }

        private void UpdateGhostTint()
        {
            if (ghostRenderers == null || ghostRenderers.Length == 0) return;
            InventorySystem inv = FindAnyObjectByType<InventorySystem>();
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

        public bool CanInteract(PlayerInteractor interactor) => interactor != null && interactor.Inventory != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (interactor == null || interactor.Inventory == null) return;
            InventorySystem inv = interactor.Inventory;
            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();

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
                tracker?.ShowTransientMessage("Iron Furnace built! Press [E] to smelt Iron Ore into Iron Ingots!", 3.2f);
                return;
            }

            if (inv.HasItem(ItemId.IronOre, 2))
            {
                inv.RemoveItemAmount(ItemId.IronOre, 2);
                bool usedWood = inv.HasItem(ItemId.Wood, 1);
                if (usedWood) inv.RemoveItemAmount(ItemId.Wood, 1);
                int ingotsOut = usedWood ? 3 : 2;
                inv.AddItemAmount(ItemId.IronIngot, ingotsOut);

                ProceduralSfx.PlayAtPoint("anvil", transform.position, 0.85f);
                ProceduralVfxFactory.SpawnFireIgnitionFlash(transform.position + Vector3.up * 1.1f, 1.25f);
                ProceduralVfxFactory.SpawnSwordImpactBurst(transform.position + Vector3.up * 1.2f);
                FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-0.6f, 0f, 0.3f);
                tracker?.NotifyIngotSmelted(ingotsOut);
                string bonusMsg = usedWood ? " (Coal+Wood Bonus!)" : "";
                tracker?.ShowTransientMessage($"Smelted +{ingotsOut} Iron Ingots{bonusMsg}! Deliver to Smith Nolant or sell at Trading Post!", 3.2f);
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

            tracker?.ShowTransientMessage("Mine 2 Iron Ore inside the Mine first, then press [E] to smelt Iron Ingots!", 2.5f);
        }
    }
}
