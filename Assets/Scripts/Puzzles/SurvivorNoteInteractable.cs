using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Collectible/readable survivor journal logbook advancing the LAST SIGNAL narrative.
    /// </summary>
    public class SurvivorNoteInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string noteTitle = "Survivor Log";
        [SerializeField, TextArea(2, 4)] private string noteText = "Find the radio.";

        private static int notesReadCount;
        private static int totalNotesCount = 5;

        private bool alreadyRead;

        public static int NotesReadCount => notesReadCount;
        public static int TotalNotesCount => totalNotesCount;

        public string InteractionPrompt => alreadyRead
            ? $"Re-read {noteTitle} [E]"
            : $"Read {noteTitle} [E]";

        private void Awake()
        {
            notesReadCount = 0;
        }

        public void Configure(string title, string body, int total = 5)
        {
            noteTitle = title;
            noteText = body;
            totalNotesCount = Mathf.Max(1, total);
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return interactor != null;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!alreadyRead)
            {
                alreadyRead = true;
                notesReadCount = Mathf.Min(totalNotesCount, notesReadCount + 1);
            }

            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.55f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 0.2f, new Color(1f, 0.88f, 0.42f, 0.95f));
            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            tracker?.NotifyLogRead(noteTitle, notesReadCount, totalNotesCount);
            CampaignStoryManager.EnsureInScene()?.NotifyLoreDiscovered(noteTitle, noteText);
        }
    }
}
