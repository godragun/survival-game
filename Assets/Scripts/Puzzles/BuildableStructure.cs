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
    /// Features ghost pulse highlight and ground-ready visual swap.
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

            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
            float pulse = 0.35f + 0.35f * Mathf.Sin(Time.time * 3.0f);
            Color em = new Color(0.32f, 0.85f, 1f) * pulse;
            for (int i = 0; i < ghostRenderers.Length; i++)
            {
                Renderer r = ghostRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(propertyBlock);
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
