using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gamora.LastSignal
{
    public enum ArchipelagoQuestId
    {
        None = 0,
        CatchFishContract = 1,
        SmeltIronContract = 2,
        HuntWildlifeContract = 3,
        ClearInfectedContract = 4
    }

    [Serializable]
    public sealed class ArchipelagoContract
    {
        public ArchipelagoQuestId id;
        public string title;
        public string description;
        public int targetCount;
        public int progressCount;
        public int rewardCoins;
        public ItemId bonusItem;
        public int bonusItemCount;
        public bool accepted;
        public bool completed;

        public bool IsReadyToTurnIn => accepted && !completed && progressCount >= targetCount;
    }

    /// <summary>
    /// Manages optional Archipelago side-contracts assigned by NPCs across the islands
    /// (Fishing, Iron Smelting, Wildlife Hunting, and Infected Clearing).
    /// </summary>
    public class ArchipelagoQuestManager : MonoBehaviour
    {
        public static ArchipelagoQuestManager Instance { get; private set; }

        private readonly Dictionary<ArchipelagoQuestId, ArchipelagoContract> contracts =
            new Dictionary<ArchipelagoQuestId, ArchipelagoContract>();

        public event Action OnContractsChanged;

        public static ArchipelagoQuestManager EnsureInScene()
        {
            if (Instance != null) return Instance;
            ArchipelagoQuestManager existing = FindAnyObjectByType<ArchipelagoQuestManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("ArchipelagoQuestManager");
            return go.AddComponent<ArchipelagoQuestManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            InitializeDefaults();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitializeDefaults()
        {
            contracts.Clear();
            Register(new ArchipelagoContract
            {
                id = ArchipelagoQuestId.CatchFishContract,
                title = "Catch 3 Lagoon Fish",
                description = "Sail North to Fisherman's Shoal and catch 3 Raw Fish [E].",
                targetCount = 3,
                rewardCoins = 65,
                bonusItem = ItemId.Medkit,
                bonusItemCount = 1
            });
            Register(new ArchipelagoContract
            {
                id = ArchipelagoQuestId.SmeltIronContract,
                title = "Forge 2 Iron Ingots",
                description = "Sail South-East to Iron Ridge, mine Iron Ore inside the Mine, and smelt 2 Iron Ingots at the Iron Furnace.",
                targetCount = 2,
                rewardCoins = 95,
                bonusItem = ItemId.Medkit,
                bonusItemCount = 2
            });
            Register(new ArchipelagoContract
            {
                id = ArchipelagoQuestId.HuntWildlifeContract,
                title = "Hunt 3 Wild Island Animals",
                description = "Sail North-West to Wilds Mountain Island — hunt Hens or the Cave Tiger for Meat & Pelts (or tame a Horse!).",
                targetCount = 3,
                rewardCoins = 85,
                bonusItem = ItemId.CookedMeat,
                bonusItemCount = 2
            });
            Register(new ArchipelagoContract
            {
                id = ArchipelagoQuestId.ClearInfectedContract,
                title = "Purge 4 Infected",
                description = "Eliminate 4 Infected zombies in the Quarantine Zones.",
                targetCount = 4,
                rewardCoins = 80,
                bonusItem = ItemId.Wood,
                bonusItemCount = 4
            });
        }

        private void Register(ArchipelagoContract c)
        {
            contracts[c.id] = c;
        }

        public ArchipelagoContract GetContract(ArchipelagoQuestId id)
        {
            return contracts.TryGetValue(id, out ArchipelagoContract c) ? c : null;
        }

        public bool AcceptContract(ArchipelagoQuestId id)
        {
            ArchipelagoContract c = GetContract(id);
            if (c == null || c.completed || c.accepted) return false;
            c.accepted = true;
            OnContractsChanged?.Invoke();
            return true;
        }

        public bool TurnInContract(ArchipelagoQuestId id, InventorySystem inventory)
        {
            ArchipelagoContract c = GetContract(id);
            if (c == null || !c.IsReadyToTurnIn) return false;

            c.completed = true;
            if (inventory != null)
            {
                if (c.rewardCoins > 0) inventory.AddItemAmount(ItemId.Coin, c.rewardCoins);
                if (c.bonusItem != ItemId.None && c.bonusItemCount > 0)
                {
                    inventory.AddItemAmount(c.bonusItem, c.bonusItemCount);
                }
            }

            FindAnyObjectByType<ObjectiveTracker>()?.NotifyQuestCompleted();
            OnContractsChanged?.Invoke();
            return true;
        }

        public void NotifyFishCaught(int count = 1) => AdvanceProgress(ArchipelagoQuestId.CatchFishContract, count);
        public void NotifyIngotSmelted(int count = 1) => AdvanceProgress(ArchipelagoQuestId.SmeltIronContract, count);
        public void NotifyAnimalHunted(int count = 1) => AdvanceProgress(ArchipelagoQuestId.HuntWildlifeContract, count);
        public void NotifyZombieKilled(int count = 1) => AdvanceProgress(ArchipelagoQuestId.ClearInfectedContract, count);

        private void AdvanceProgress(ArchipelagoQuestId id, int delta)
        {
            ArchipelagoContract c = GetContract(id);
            if (c == null || c.completed || delta <= 0) return;

            bool wasReady = c.IsReadyToTurnIn;
            c.progressCount = Mathf.Min(c.targetCount, c.progressCount + delta);

            // Auto-accept progress gracefully if player completes tasks before talking to NPC
            if (!wasReady && c.accepted && c.IsReadyToTurnIn)
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                    $"Contract Complete: '{c.title}'! Return to an NPC to claim +{c.rewardCoins} Gold Coins!", 3.2f);
            }

            OnContractsChanged?.Invoke();
        }

        public string BuildActiveContractBanner()
        {
            foreach (ArchipelagoContract c in contracts.Values)
            {
                if (c != null && c.accepted && !c.completed)
                {
                    string status = c.IsReadyToTurnIn
                        ? "READY TO TURN IN!"
                        : $"{c.progressCount}/{c.targetCount}";
                    return $"Contract: {c.title} ({status})";
                }
            }

            return string.Empty;
        }
    }
}
