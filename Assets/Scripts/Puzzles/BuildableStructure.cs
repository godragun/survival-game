using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Spend chopped Wood (ItemId.Wood) to build/repair island structures:
    /// e.g., Wooden Cove Pier, Rescue Signal Bonfire, or Survivor Campfire Torch.
    /// </summary>
    public class BuildableStructure : MonoBehaviour, IInteractable
    {
        [Header("Build Config")]
        [SerializeField] private string structureName = "Signal Bonfire";
        [SerializeField] private int woodCost = 2;
        [SerializeField] private string completedMessage = "Built Signal Bonfire!";

        [Header("Visuals")]
        [SerializeField] private GameObject unbuiltGhostRoot;
        [SerializeField] private GameObject builtStructureRoot;

        private bool built;

        public bool IsBuilt => built;

        public string InteractionPrompt => built
            ? $"{structureName} Complete"
            : $"Build {structureName} (Needs {woodCost} Wood) [E]";

        public void Configure(string displayName, int cost, string message, GameObject ghostRoot, GameObject builtRoot)
        {
            structureName = displayName;
            woodCost = Mathf.Max(1, cost);
            completedMessage = message;
            unbuiltGhostRoot = ghostRoot;
            builtStructureRoot = builtRoot;

            if (unbuiltGhostRoot != null) unbuiltGhostRoot.SetActive(true);
            if (builtStructureRoot != null) builtStructureRoot.SetActive(false);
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

            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(completedMessage, 3.2f);
        }
    }
}
