using System.Collections.Generic;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Interactive island campfire/brazier: light it with [E] (using 1 Wood or flint) to spawn roaring Fire VFX + warmth light.
    /// Also provides passive warmth healing to nearby players via PlayerHealth.
    /// </summary>
    public class CampfireInteractable : MonoBehaviour, IInteractable
    {
        private static readonly List<CampfireInteractable> ActiveFires = new List<CampfireInteractable>();

        [SerializeField] private bool requiresWood = false;
        [SerializeField] private GameObject fireEffectsRoot;
        [SerializeField] private Light fireLight;

        private bool lit;

        public bool IsLit => lit;

        public static bool IsPointNearLitFire(Vector3 worldPos, float maxRadius)
        {
            float rSq = maxRadius * maxRadius;
            for (int i = ActiveFires.Count - 1; i >= 0; i--)
            {
                CampfireInteractable fire = ActiveFires[i];
                if (fire == null)
                {
                    ActiveFires.RemoveAt(i);
                    continue;
                }

                if (fire.lit && (fire.transform.position - worldPos).sqrMagnitude <= rSq)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnEnable()
        {
            if (!ActiveFires.Contains(this))
            {
                ActiveFires.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveFires.Remove(this);
        }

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
            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            tracker?.NotifyCampfireLit();
            tracker?.ShowTransientMessage("Campfire lit! Warm beacon burning (+15 HP/s nearby).", 2.8f);
        }

        private void ApplyState()
        {
            if (fireEffectsRoot != null) fireEffectsRoot.SetActive(lit);
            if (fireLight != null) fireLight.enabled = lit;
        }
    }
}
