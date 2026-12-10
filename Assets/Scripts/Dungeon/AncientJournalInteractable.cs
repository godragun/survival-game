using UnityEngine;

namespace Gamora.LastSignal
{
    public class AncientJournalInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => "Read Expedition Research Journal [E]";

        public bool CanInteract(PlayerInteractor interactor) => interactor != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            CampaignStoryManager.Instance?.NotifyAncientJournalRead();

            NpcDialogueOverlay dlg = NpcDialogueOverlay.EnsureOnCanvas();
            string msg =
                "ANCIENT RESEARCH LOG — CLASSIFIED:\n\n" +
                "\"The final component was never forged by man. It rests beneath the mountain on Dragon's Rest Island, guarded by something ancient.\"\n\n" +
                "• Bring the Iron Ridge Rifle & plenty of Ammo — or sneak silently past the pillars of Floor 4 to claim the ANCIENT SIGNAL CORE from the Golden Vault!";
            if (dlg != null)
            {
                dlg.OpenConversation("Military Research Journal", msg, transform.position, "Acknowledge Mission", () => dlg.Close(true), null, null);
            }
            else
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(msg, 4.5f);
            }
        }
    }
}
