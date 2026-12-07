using System.Text;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Tracks mission objectives & HUD inventory summary across crates, generator, power cables, and radio.
    /// </summary>
    public class ObjectiveTracker : MonoBehaviour
    {
        [SerializeField] private string currentObjective =
            "Explore the beach, break Wooden Crates for parts, cross the Bridge, and power the Generator.";
        [SerializeField] private float transientMessageTimeLeft;
        [SerializeField] private string transientMessage = string.Empty;

        public string CurrentObjective => string.IsNullOrEmpty(transientMessage) ? currentObjective : transientMessage;

        public void SetObjective(string objective)
        {
            if (string.IsNullOrWhiteSpace(objective))
            {
                return;
            }

            currentObjective = objective;
        }

        public void ShowTransientMessage(string message, float seconds)
        {
            transientMessage = message;
            transientMessageTimeLeft = Mathf.Max(0.1f, seconds);
        }

        private void Update()
        {
            if (transientMessageTimeLeft <= 0f)
            {
                return;
            }

            transientMessageTimeLeft -= Time.unscaledDeltaTime;
            if (transientMessageTimeLeft <= 0f)
            {
                transientMessage = string.Empty;
            }
        }

        public void NotifyCrateOpened(ItemId item, InventorySystem inventory = null)
        {
            NotifyItemCollected(item, inventory);
        }

        public void NotifyItemCollected(ItemId item, InventorySystem inventory = null)
        {
            string name = CollectibleItem.FormatItemName(item);
            if (inventory != null && inventory.HasItem(ItemId.Fuse))
            {
                SetObjective($"Collected {name}! Cross the Bridge and insert the Fuse into the Generator.");
            }
            else if (inventory != null && inventory.HasItem(ItemId.PowerCell) && inventory.HasItem(ItemId.RadioModule))
            {
                SetObjective($"Collected {name}! Power the Generator & Cable Nodes, then repair the Military Radio.");
            }
            else
            {
                SetObjective($"Collected {name}. Search Wooden Crates for Fuse, Power Cell & Radio Module.");
            }
        }

        public void NotifyGeneratorStarted()
        {
            SetObjective("Generator online! Follow the Power Cable path and connect each node [E].");
        }

        public void NotifyCableProgress(int connected, int total)
        {
            SetObjective($"Power Cable connected ({connected}/{total}). Follow the cable toward the Military Radio.");
        }

        public void NotifyPowerRestored()
        {
            SetObjective("Radio powered! Climb to the Radio Overlook, repair the Military Radio, and transmit.");
        }

        public void NotifyRadioRepaired()
        {
            SetObjective("Military Radio repaired! Transmitting rescue signal...");
        }

        public string BuildInventorySummary(InventorySystem inventory, GeneratorStation generator = null, PowerCableNetwork network = null)
        {
            StringBuilder sb = new StringBuilder();
            if (inventory != null)
            {
                bool hasFuse = inventory.HasItem(ItemId.Fuse) || (generator != null && generator.IsRunning);
                bool hasCell = inventory.HasItem(ItemId.PowerCell);
                bool hasMod = inventory.HasItem(ItemId.RadioModule);
                int wood = inventory.GetCount(ItemId.Wood);
                sb.Append($"Parts: {(hasFuse ? "[OK]" : "[  ]")} Fuse  |  {(hasCell ? "[OK]" : "[  ]")} Power Cell  |  {(hasMod ? "[OK]" : "[  ]")} Radio Module  |  Wood: {wood}");
            }
            else
            {
                sb.Append("Parts: none");
            }

            if (network != null)
            {
                sb.Append($"    •    Cables: {network.ConnectedCount}/{network.TotalNodes}");
            }

            sb.Append($"    •    Logs: {SurvivorNoteInteractable.NotesReadCount}/{SurvivorNoteInteractable.TotalNotesCount}");
            sb.Append($"    •    Oxygen: {Mathf.RoundToInt(HazardZone.CurrentOxygen01 * 100f)}%");
            return sb.ToString();
        }
    }
}
