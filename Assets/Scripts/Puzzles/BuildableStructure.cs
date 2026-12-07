using UnityEngine;

namespace Gamora.LastSignal
{
    public enum StructureCategory
    {
        SignalBonfire = 0,
        WoodenPier = 1,
        DefensiveBarricade = 2,
        WatchtowerPlatform = 3,
        TrailTorch = 4
    }

    /// <summary>
    /// Spend chopped Wood (ItemId.Wood) to build/repair island structures:
    /// Wooden Cove Pier, Rescue Signal Bonfire, Defensive Barricade, Watchtower Platform, or Trail Torch.
    /// Features affordance-colored ghost pulse, ground-ready visual swap, and build burst VFX.
    /// </summary>
    public class BuildableStructure : MonoBehaviour, IInteractable
    {
        [Header("Build Config")]
        [SerializeField] private StructureCategory category = StructureCategory.SignalBonfire;
        [SerializeField] private string structureName = "Signal Bonfire";
        [SerializeField] private int woodCost = 2;
        [SerializeField] private string completedMessage = "Built Signal Bonfire!";

        [Header("Visuals")]
        [SerializeField] private GameObject unbuiltGhostRoot;
        [SerializeField] private GameObject builtStructureRoot;

        private bool built;
        private Renderer[] ghostRenderers;
        private MaterialPropertyBlock propertyBlock;
        private InventorySystem cachedInventory;
        private float nearHighlight;

        public StructureCategory Category => category;
        public bool IsBuilt => built;

        public string InteractionPrompt => built
            ? $"{structureName} Complete"
            : $"Build {structureName} (Needs {woodCost} Wood) [E]";

        public void Configure(string displayName, int cost, string message, GameObject ghostRoot, GameObject builtRoot, StructureCategory structureCategory = StructureCategory.SignalBonfire)
        {
            category = structureCategory;
            structureName = displayName;
            woodCost = Mathf.Max(1, cost);
            completedMessage = message;
            unbuiltGhostRoot = ghostRoot;
            builtStructureRoot = builtRoot;

            if (unbuiltGhostRoot != null)
            {
                unbuiltGhostRoot.SetActive(true);
                ghostRenderers = unbuiltGhostRoot.GetComponentsInChildren<Renderer>(true);
            }

            if (builtStructureRoot != null) builtStructureRoot.SetActive(false);
        }

        private void Update()
        {
            if (built || unbuiltGhostRoot == null || !unbuiltGhostRoot.activeInHierarchy)
            {
                return;
            }

            if (ghostRenderers == null)
            {
                ghostRenderers = unbuiltGhostRoot.GetComponentsInChildren<Renderer>(true);
            }

            if (ghostRenderers == null || ghostRenderers.Length == 0)
            {
                return;
            }

            if (cachedInventory == null)
            {
                cachedInventory = FindAnyObjectByType<InventorySystem>();
            }

            bool canAfford = cachedInventory != null && cachedInventory.HasItem(ItemId.Wood, woodCost);

            FirstPersonPlayerController player = FindAnyObjectByType<FirstPersonPlayerController>();
            float dist = player != null ? Vector3.Distance(player.transform.position, transform.position) : 99f;
            float nearTarget = dist < 4.5f ? 1f : 0.35f;
            nearHighlight = Mathf.MoveTowards(nearHighlight, nearTarget, Time.deltaTime * 3.5f);

            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
            float pulse = 0.28f + 0.42f * Mathf.Sin(Time.time * 3.2f);
            Color baseTint = canAfford
                ? new Color(0.25f, 0.95f, 0.55f)
                : new Color(0.95f, 0.28f, 0.22f);
            Color em = baseTint * (pulse * nearHighlight);

            for (int i = 0; i < ghostRenderers.Length; i++)
            {
                Renderer r = ghostRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_BaseColor", Color.Lerp(new Color(0.55f, 0.55f, 0.55f, 0.55f), baseTint, 0.45f));
                propertyBlock.SetColor("_Color", Color.Lerp(new Color(0.55f, 0.55f, 0.55f, 0.55f), baseTint, 0.45f));
                propertyBlock.SetColor("_EmissionColor", em);
                r.SetPropertyBlock(propertyBlock);
            }
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return !built && interactor != null;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (built || interactor == null || interactor.Inventory == null)
            {
                return;
            }

            if (!interactor.Inventory.HasItem(ItemId.Wood, woodCost))
            {
                int have = interactor.Inventory.GetCount(ItemId.Wood);
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                    $"Need {woodCost} Wood to build {structureName} (you have {have}). Use your Sword [Left-Click] to chop trees!", 3f);
                return;
            }

            interactor.Inventory.RemoveItemAmount(ItemId.Wood, woodCost);
            built = true;
            ProceduralSfx.PlayAtPoint("build", transform.position, 0.85f);
            ProceduralVfxFactory.SpawnWoodDustBurst(transform.position + Vector3.up * 0.8f);
            ProceduralVfxFactory.SpawnBurst(
                "VFX_BuildComplete",
                transform.position + Vector3.up * 1.1f,
                new Color(0.45f, 1f, 0.72f, 0.95f),
                new Color(1f, 0.92f, 0.45f, 0.85f),
                count: 20, minSpeed: 1.6f, maxSpeed: 4.2f,
                minSize: 0.08f, maxSize: 0.2f, lifetime: 0.55f, gravity: 0.2f, radius: 0.45f);

            FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-0.55f, 0f, 0.2f);

            if (unbuiltGhostRoot != null) unbuiltGhostRoot.SetActive(false);
            if (builtStructureRoot != null) builtStructureRoot.SetActive(true);

            // Built deck/ramp/barricade structures provide their own detailed child colliders;
            // disable the ghost-volume collider so it never blocks ramps or piers.
            if (category != StructureCategory.SignalBonfire)
            {
                Collider rootCol = GetComponent<Collider>();
                if (rootCol != null) rootCol.enabled = false;
            }

            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            tracker?.NotifyStructureBuilt(structureName);
            tracker?.ShowTransientMessage(completedMessage, 3.2f);
        }
    }
}
