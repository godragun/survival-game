using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Interactive island campfire/brazier: light it with [E] (using 1 Wood or flint) to spawn roaring Fire VFX + warmth light.
    /// </summary>
    public class CampfireInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private bool requiresWood = false;
        [SerializeField] private GameObject fireEffectsRoot;
        [SerializeField] private Light fireLight;

        private bool lit;

        public bool IsLit => lit;

        public string InteractionPrompt => lit
            ? "Campfire Burning"
            : (requiresWood ? "Light Campfire (Needs 1 Wood) [E]" : "Light Campfire [E]");

        public void Configure(bool startLit, bool needsWood, GameObject vfxRoot, Light lightRef)
        {
            lit = startLit;
            requiresWood = needsWood;
            fireEffectsRoot = vfxRoot;
            fireLight = lightRef;
            ApplyState();
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return !lit && interactor != null;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (lit || interactor == null) return;

            if (requiresWood)
            {
                if (interactor.Inventory == null || !interactor.Inventory.HasItem(ItemId.Wood, 1))
                {
                    FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                        "Need 1 Wood to light this campfire. Chop a palm tree with your Sword [Click]!", 2.8f);
                    return;
                }

                interactor.Inventory.RemoveItemAmount(ItemId.Wood, 1);
            }

            lit = true;
            ProceduralSfx.PlayAtPoint("build", transform.position, 0.7f);
            ApplyState();
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Campfire lit! Warm beacon burning.", 2.4f);
        }

        private void ApplyState()
        {
            if (fireEffectsRoot != null) fireEffectsRoot.SetActive(lit);
            if (fireLight != null) fireLight.enabled = lit;
        }
    }
}
