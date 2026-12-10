using System;
using System.Text;
using UnityEngine;

namespace Gamora.LastSignal
{
    public enum StoryChapter
    {
        Chapter1_StrandedAndFirstLight = 1,
        Chapter2_CrossingAndQuarantine = 2,
        Chapter3_PoweringTheGrid = 3,
        Chapter4_RadioAndSignalLock = 4,
        Chapter5_LastSignalSent = 5,
        Chapter6_TheLastSignal = 6
    }

    /// <summary>
    /// Tracks ordered GAMORA 5-Chapter storyline, run statistics, HUD inventory summary, and transient cues.
    /// </summary>
    public class ObjectiveTracker : MonoBehaviour
    {
        [SerializeField] private StoryChapter currentChapter = StoryChapter.Chapter1_StrandedAndFirstLight;
        [SerializeField] private string currentObjective =
            "Read Beach Log #1 [E], chop palms for Wood [Click], light Campfire or open crates, then cross the Bridge.";
        [SerializeField] private float transientMessageTimeLeft;
        [SerializeField] private string transientMessage = string.Empty;

        public StoryChapter CurrentChapter => currentChapter;
        /// <summary>Stable chapter objective — never overwritten by transient toasts.</summary>
        public string CurrentObjective => currentObjective;
        /// <summary>Ephemeral toast/banner text for HUD toast layer.</summary>
        public string TransientMessage => transientMessage;
        public bool HasTransientMessage => !string.IsNullOrEmpty(transientMessage);

        public float ElapsedSeconds { get; private set; }
        public int CratesOpenedCount { get; private set; }
        public int ZombiesDefeatedCount { get; private set; }
        public int StructuresBuiltCount { get; private set; }
        public int CampfiresLitCount { get; private set; }
        public int MiniGamesCompletedCount { get; private set; }
        public int FishCaughtCount { get; private set; }
        public int OreSmeltedCount { get; private set; }
        public int AnimalsHuntedCount { get; private set; }
        public int QuestsCompletedCount { get; private set; }

        public event Action<StoryChapter, StoryChapter> OnChapterChanged;

        public string CurrentChapterTitle
        {
            get
            {
                if (CampaignStoryManager.Instance != null)
                {
                    return CampaignStoryManager.Instance.GetChapterTitle(CampaignStoryManager.Instance.CurrentChapter);
                }

                return currentChapter switch
                {
                    StoryChapter.Chapter1_StrandedAndFirstLight => "CH 1 • THE CRASH",
                    StoryChapter.Chapter2_CrossingAndQuarantine => "CH 2 • THE FORGOTTEN GRID",
                    StoryChapter.Chapter3_PoweringTheGrid => "CH 3 • IRON RIDGE: FORGING SURVIVAL",
                    StoryChapter.Chapter4_RadioAndSignalLock => "CH 4 • THE WILDS: NATURE'S ALLIANCE",
                    StoryChapter.Chapter5_LastSignalSent => "CH 5 • THE DECREPIT DUNGEON",
                    StoryChapter.Chapter6_TheLastSignal => "CH 6 • THE LAST SIGNAL",
                    _ => "LAST SIGNAL"
                };
            }
        }

        private void Awake()
        {
            ElapsedSeconds = 0f;
            CratesOpenedCount = 0;
            ZombiesDefeatedCount = 0;
            StructuresBuiltCount = 0;
            CampfiresLitCount = 0;
            MiniGamesCompletedCount = 0;
            FishCaughtCount = 0;
            OreSmeltedCount = 0;
            AnimalsHuntedCount = 0;
            QuestsCompletedCount = 0;
            currentChapter = StoryChapter.Chapter1_StrandedAndFirstLight;
        }

        private void Update()
        {
            GameState state = GameStateManager.Instance != null ? GameStateManager.Instance.CurrentState : GameState.Exploring;
            if (state == GameState.Exploring || state == GameState.SignalTransmitting || state == GameState.MiniGame)
            {
                ElapsedSeconds += Time.unscaledDeltaTime;
            }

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

        public void SetObjective(string objective)
        {
            if (string.IsNullOrWhiteSpace(objective))
            {
                return;
            }

            currentObjective = objective;
        }

        public void AdvanceToChapter(StoryChapter chapter, string newObjective = null, bool showChapterBanner = true)
        {
            if (chapter > currentChapter)
            {
                StoryChapter previous = currentChapter;
                currentChapter = chapter;
                OnChapterChanged?.Invoke(previous, currentChapter);

                if (showChapterBanner)
                {
                    ShowTransientMessage($"[{CurrentChapterTitle}] {newObjective ?? currentObjective}", 3.6f);
                }
            }

            if (!string.IsNullOrWhiteSpace(newObjective))
            {
                currentObjective = newObjective;
            }
        }

        public void ShowTransientMessage(string message, float seconds)
        {
            transientMessage = message;
            transientMessageTimeLeft = Mathf.Max(0.1f, seconds);
        }

        public void NotifyLogRead(string noteTitle, int notesRead, int totalNotes)
        {
            if (currentChapter == StoryChapter.Chapter1_StrandedAndFirstLight && notesRead == 1)
            {
                SetObjective("Gather supplies from Crates, light a Campfire or Bonfire, and cross the Bridge east.");
            }
        }

        public void NotifyCampfireLit()
        {
            CampfiresLitCount++;
            if (currentChapter == StoryChapter.Chapter1_StrandedAndFirstLight)
            {
                SetObjective("First light lit! Grab crate supplies and cross the Lagoon Bridge into the Quarantine Zone.");
            }
        }

        public void NotifyStructureBuilt(string structureName)
        {
            StructuresBuiltCount++;
            if (currentChapter == StoryChapter.Chapter1_StrandedAndFirstLight)
            {
                SetObjective($"{structureName} built! Cross the Lagoon Bridge to explore the Quarantine Zone & Generator.");
            }
        }

        public void NotifyCrateOpened(ItemId item, InventorySystem inventory = null)
        {
            CratesOpenedCount++;
            NotifyItemCollected(item, inventory);
        }

        public void NotifyItemCollected(ItemId item, InventorySystem inventory = null)
        {
            string name = CollectibleItem.FormatItemName(item);
            if (item == ItemId.Medkit)
            {
                ShowTransientMessage("Collected Medkit! Press [H] anytime to heal +45 HP.", 2.8f);
                return;
            }

            if (item == ItemId.Wood)
            {
                return;
            }

            if (inventory != null && inventory.HasItem(ItemId.Fuse) && currentChapter < StoryChapter.Chapter3_PoweringTheGrid)
            {
                SetObjective($"Collected {name}! Cross the Bridge to the Generator Station and insert the Fuse [E].");
            }
            else if (inventory != null && inventory.HasItem(ItemId.PowerCell) && inventory.HasItem(ItemId.RadioModule))
            {
                if (currentChapter >= StoryChapter.Chapter4_RadioAndSignalLock)
                {
                    SetObjective($"Collected {name}! Climb to the Radio Overlook to repair & tune the Military Radio.");
                }
                else
                {
                    SetObjective($"Collected {name}! Power the Generator & Cable Nodes, then restore the Military Radio.");
                }
            }
            else
            {
                SetObjective($"Collected {name}. Search Crates across the island for Fuse, Power Cell & Radio Module.");
            }
        }

        public void NotifyEnteredZone(StoryChapter chapter, string objectiveText)
        {
            AdvanceToChapter(chapter, objectiveText);
        }

        public void NotifyZombieDefeated()
        {
            ZombiesDefeatedCount++;
            ArchipelagoQuestManager.Instance?.NotifyZombieKilled();
        }

        public void NotifyFishCaught(int amount = 1)
        {
            FishCaughtCount += Mathf.Max(1, amount);
            ArchipelagoQuestManager.Instance?.NotifyFishCaught(amount);
        }

        public void NotifyIngotSmelted(int amount = 1)
        {
            OreSmeltedCount += Mathf.Max(1, amount);
            ArchipelagoQuestManager.Instance?.NotifyIngotSmelted(amount);
        }

        public void NotifyAnimalHunted()
        {
            AnimalsHuntedCount++;
            ArchipelagoQuestManager.Instance?.NotifyAnimalHunted();
        }

        public void NotifyQuestCompleted()
        {
            QuestsCompletedCount++;
        }

        public void NotifyGeneratorStarted()
        {
            AdvanceToChapter(
                StoryChapter.Chapter3_PoweringTheGrid,
                "Generator online! Follow the Power Cable path and connect each node [E].");
        }

        public void NotifyCableProgress(int connected, int total)
        {
            AdvanceToChapter(
                StoryChapter.Chapter3_PoweringTheGrid,
                $"Power Cable connected ({connected}/{total}). Connect the remaining relays toward the Radio Overlook.");
        }

        public void NotifyPowerRestored()
        {
            CampaignStoryManager.Instance?.NotifyGeneratorAndGridRestored();
            AdvanceToChapter(
                StoryChapter.Chapter3_PoweringTheGrid,
                "Power is back! But the Radio lacks an Ancient Signal Core. Sail to Iron Ridge to forge weapons first!");
        }

        public void NotifyMiniGameCompleted(string miniGameName)
        {
            MiniGamesCompletedCount++;
            ShowTransientMessage($"{miniGameName} Complete!", 2.4f);
        }

        public void NotifyRadioRepaired()
        {
            AdvanceToChapter(
                StoryChapter.Chapter6_TheLastSignal,
                "Radio repaired! Align the frequency on the Tuning Console to transmit the Last Signal.");
        }

        public void NotifyVictory()
        {
            CampaignStoryManager.Instance?.NotifyRescueConfirmed();
            AdvanceToChapter(
                StoryChapter.Chapter6_TheLastSignal,
                "LAST SIGNAL — RESCUE CONFIRMED!",
                showChapterBanner: false);
        }

        public string BuildInventorySummary(InventorySystem inventory, GeneratorStation generator = null, PowerCableNetwork network = null)
        {
            StringBuilder sb = new StringBuilder();
            if (inventory != null)
            {
                bool hasFuse = inventory.HasItem(ItemId.Fuse) || (generator != null && generator.IsRunning);
                bool hasCell = inventory.HasItem(ItemId.PowerCell);
                bool hasMod = inventory.HasItem(ItemId.RadioModule);
                bool hasCore = inventory.HasItem(ItemId.AncientSignalCore);
                int wood = inventory.GetCount(ItemId.Wood);
                int medkits = inventory.GetCount(ItemId.Medkit);
                int coins = inventory.GetCount(ItemId.Coin);
                int ammo = inventory.GetCount(ItemId.RifleAmmo);
                int ore = inventory.GetCount(ItemId.IronOre);
                int cobalt = inventory.GetCount(ItemId.CobaltOre);
                int emerald = inventory.GetCount(ItemId.Emerald);
                int ingots = inventory.GetCount(ItemId.IronIngot);
                int scrap = inventory.GetCount(ItemId.ScrapMetal);
                int eggs = inventory.GetCount(ItemId.Egg);
                sb.Append($"Signal: {(hasFuse ? "[OK]" : "[ ]")}Fuse {(hasCell ? "[OK]" : "[ ]")}Cell {(hasMod ? "[OK]" : "[ ]")}Mod {(hasCore ? "[OK]" : "[ ]")}Relic  |  Wood:{wood} Meds:{medkits} Gold:{coins}");
                if (ammo > 0 || inventory.HasItem(ItemId.IronRidgeRifle))
                {
                    sb.Append($"  |  Ammo:{ammo}");
                }
                if (ore > 0 || ingots > 0 || scrap > 0 || cobalt > 0 || emerald > 0 || eggs > 0)
                {
                    sb.Append($"  |  Ore:{ore} Ingot:{ingots} Scrap:{scrap} Cobalt:{cobalt} Gem:{emerald} Eggs:{eggs}");
                }
            }
            else
            {
                sb.Append("Parts: none");
            }

            if (network != null)
            {
                sb.Append($"  •  Cables:{network.ConnectedCount}/{network.TotalNodes}");
            }

            sb.Append($"  •  Logs:{SurvivorNoteInteractable.NotesReadCount}/{SurvivorNoteInteractable.TotalNotesCount}");
            sb.Append($"  •  O2:{Mathf.RoundToInt(HazardZone.CurrentOxygen01 * 100f)}%");
            return sb.ToString();
        }

        public string BuildRunStatsSummary(InventorySystem inventory = null)
        {
            int totalSecs = Mathf.Max(0, Mathf.RoundToInt(ElapsedSeconds));
            int mins = totalSecs / 60;
            int secs = totalSecs % 60;
            int wood = inventory != null ? inventory.GetCount(ItemId.Wood) : 0;

            return
                $"Time: {mins:00}:{secs:00}   |   Logs Read: {SurvivorNoteInteractable.NotesReadCount}/{SurvivorNoteInteractable.TotalNotesCount}   |   Crates Opened: {CratesOpenedCount}\n" +
                $"Infected Defeated: {ZombiesDefeatedCount}   |   Fish Caught: {FishCaughtCount}   |   Ingots Smelted: {OreSmeltedCount}   |   Wildlife Hunted: {AnimalsHuntedCount}\n" +
                $"Structures Built: {StructuresBuiltCount}   |   Contracts Done: {QuestsCompletedCount}   |   Relays Solved: {MiniGamesCompletedCount}   |   Wood Left: {wood}";
        }

        public string BuildNavigationHint(
            Transform player,
            InventorySystem inventory,
            GeneratorStation generator,
            PowerCableNetwork network,
            MilitaryRadioStation radio)
        {
            if (player == null)
            {
                return string.Empty;
            }

            if (currentChapter == StoryChapter.Chapter6_TheLastSignal && CampaignStoryManager.Instance != null && CampaignStoryManager.Instance.RescueConfirmed)
            {
                return "Rescue Beacon Active";
            }

            Transform target = null;
            string label = "";

            bool genRunning = generator != null && generator.IsRunning;
            bool hasFuse = (inventory != null && inventory.HasItem(ItemId.Fuse)) || genRunning;
            bool hasCell = inventory != null && inventory.HasItem(ItemId.PowerCell);
            bool hasMod = inventory != null && inventory.HasItem(ItemId.RadioModule);
            bool hasCore = inventory != null && inventory.HasItem(ItemId.AncientSignalCore);
            bool hasRifle = inventory != null && inventory.HasItem(ItemId.IronRidgeRifle);
            bool radioPowered = network != null && network.HasPower;

            if (!hasFuse)
            {
                target = FindCrateTarget(ItemId.Fuse);
                label = "Fuse Crate";
            }
            else if (!genRunning && generator != null)
            {
                target = generator.transform;
                label = "Generator";
            }
            else if (!radioPowered && network != null)
            {
                target = FindNextUnconnectedNode(network);
                label = $"Cable Node #{network.NextExpectedIndex + 1}";
            }
            else if (!hasCell && (radio == null || !radio.IsPartsInstalled))
            {
                target = FindCrateTarget(ItemId.PowerCell);
                label = "Power Cell Crate";
            }
            else if (!hasMod && (radio == null || !radio.IsPartsInstalled))
            {
                target = FindCrateTarget(ItemId.RadioModule);
                label = "Radio Module Crate";
            }
            else if (!hasRifle)
            {
                WeaponCraftingStation bench = FindAnyObjectByType<WeaponCraftingStation>();
                if (bench != null)
                {
                    target = bench.transform;
                    label = "Iron Ridge Rifle Bench";
                }
            }
            else if (!hasCore && (radio == null || !radio.IsPartsInstalled))
            {
                AncientSignalCorePickup core = FindAnyObjectByType<AncientSignalCorePickup>();
                AncientTreasureChest chest = FindAnyObjectByType<AncientTreasureChest>();
                target = core != null ? core.transform : (chest != null ? chest.transform : null);
                label = "Dragon's Rest / Signal Relic";
            }
            else if (radio != null)
            {
                target = radio.transform;
                label = "Military Radio";
            }

            if (target == null)
            {
                return string.Empty;
            }

            Vector3 toTarget = target.position - player.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            if (dist < 2.2f)
            {
                return $"Target: {label} (Right Here!)";
            }

            Vector3 fwd = player.forward;
            fwd.y = 0f;
            float angle = Vector3.SignedAngle(fwd.normalized, toTarget.normalized, Vector3.up);
            string dir = Mathf.Abs(angle) <= 25f ? "↑ Ahead"
                       : (angle > 25f && angle <= 70f) ? "↗ Front-Right"
                       : (angle > 70f && angle <= 115f) ? "→ Right"
                       : (angle > 115f && angle <= 155f) ? "↘ Back-Right"
                       : (angle < -25f && angle >= -70f) ? "↖ Front-Left"
                       : (angle < -70f && angle >= -115f) ? "← Left"
                       : (angle < -115f && angle >= -155f) ? "↙ Back-Left"
                       : "↓ Behind";

            return $"Target: {label} ({Mathf.RoundToInt(dist)}m {dir})";
        }

        private static Transform FindCrateTarget(ItemId item)
        {
            WoodenCrateInteractable[] crates = FindObjectsByType<WoodenCrateInteractable>();
            for (int i = 0; i < crates.Length; i++)
            {
                if (crates[i] != null && !crates[i].IsOpened && crates[i].ContainedItem == item)
                {
                    return crates[i].transform;
                }
            }

            CollectibleItem[] loose = FindObjectsByType<CollectibleItem>();
            for (int i = 0; i < loose.Length; i++)
            {
                if (loose[i] != null && loose[i].gameObject.activeInHierarchy && loose[i].ItemId == item)
                {
                    return loose[i].transform;
                }
            }

            return null;
        }

        private static Transform FindNextUnconnectedNode(PowerCableNetwork network)
        {
            PowerCableNode[] nodes = network.GetComponentsInChildren<PowerCableNode>(true);
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null && !nodes[i].IsConnected && nodes[i].NodeIndex == network.NextExpectedIndex)
                {
                    return nodes[i].transform;
                }
            }

            return network.transform;
        }
    }
}
