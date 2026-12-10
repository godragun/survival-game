using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Offline inventory supporting both unique quest items and stackable resources (e.g., Wood).
    /// </summary>
    public class InventorySystem : MonoBehaviour
    {
        [Header("Starting Items (optional)")]
        [SerializeField] private List<ItemId> startingItems = new List<ItemId>();

        private readonly Dictionary<ItemId, int> itemCounts = new Dictionary<ItemId, int>();
        private readonly HashSet<ItemId> ownedItems = new HashSet<ItemId>();

        public event Action<ItemId> OnItemAdded;
        public event Action<ItemId> OnItemRemoved;
        public event Action OnInventoryChanged;

        public IReadOnlyCollection<ItemId> Items => ownedItems;

        private void Awake()
        {
            itemCounts.Clear();
            ownedItems.Clear();

            if (startingItems == null)
            {
                return;
            }

            for (int i = 0; i < startingItems.Count; i++)
            {
                AddItemAmount(startingItems[i], 1);
            }
        }

        public int GetCount(ItemId id)
        {
            if (id == ItemId.None) return 0;
            return itemCounts.TryGetValue(id, out int c) ? c : 0;
        }

        public bool HasItem(ItemId id)
        {
            return GetCount(id) > 0;
        }

        public bool HasItem(ItemId id, int minAmount)
        {
            return GetCount(id) >= Mathf.Max(1, minAmount);
        }

        public bool HasAll(IEnumerable<ItemId> required)
        {
            if (required == null) return true;

            foreach (ItemId id in required)
            {
                if (id == ItemId.None) continue;
                if (!HasItem(id)) return false;
            }

            return true;
        }

        public static bool IsStackable(ItemId id)
        {
            return id == ItemId.Wood ||
                   id == ItemId.Medkit ||
                   id == ItemId.RawFish ||
                   id == ItemId.CookedFish ||
                   id == ItemId.IronOre ||
                   id == ItemId.IronCoreOre ||
                   id == ItemId.IronIngot ||
                   id == ItemId.RawMeat ||
                   id == ItemId.CookedMeat ||
                   id == ItemId.LeatherPelt ||
                   id == ItemId.Coin ||
                   id == ItemId.Mango ||
                   id == ItemId.ScrapMetal ||
                   id == ItemId.CobaltOre ||
                   id == ItemId.Emerald ||
                   id == ItemId.RifleAmmo ||
                   id == ItemId.Egg;
        }

        public static bool IsQuestProtected(ItemId id)
        {
            return id == ItemId.AncientSignalCore ||
                   id == ItemId.RadioModule ||
                   id == ItemId.PowerCell ||
                   id == ItemId.Fuse ||
                   id == ItemId.CableConnector ||
                   id == ItemId.IronRidgeRifle ||
                   id == ItemId.TacticalPistol ||
                   id == ItemId.PumpShotgun ||
                   id == ItemId.AssaultRifle ||
                   id == ItemId.WeaponFrame ||
                   id == ItemId.WeaponBarrel ||
                   id == ItemId.TriggerAssembly;
        }

        public Dictionary<ItemId, int> CreateSnapshot()
        {
            return new Dictionary<ItemId, int>(itemCounts);
        }

        public void RestoreSnapshot(Dictionary<ItemId, int> snapshot, bool preserveQuestProtected = true)
        {
            Dictionary<ItemId, int> kept = null;
            if (preserveQuestProtected)
            {
                kept = new Dictionary<ItemId, int>();
                foreach (var kv in itemCounts)
                {
                    if (IsQuestProtected(kv.Key) && kv.Value > 0) kept[kv.Key] = kv.Value;
                }
            }

            itemCounts.Clear();
            ownedItems.Clear();
            if (snapshot != null)
            {
                foreach (var kv in snapshot)
                {
                    if (kv.Key != ItemId.None && kv.Value > 0)
                    {
                        itemCounts[kv.Key] = kv.Value;
                        ownedItems.Add(kv.Key);
                    }
                }
            }

            if (kept != null)
            {
                foreach (var kv in kept)
                {
                    if (!itemCounts.ContainsKey(kv.Key) || itemCounts[kv.Key] < kv.Value)
                    {
                        itemCounts[kv.Key] = kv.Value;
                        ownedItems.Add(kv.Key);
                    }
                }
            }

            OnInventoryChanged?.Invoke();
        }

        public bool AddItem(ItemId id)
        {
            if (id == ItemId.None)
            {
                Debug.LogWarning("[InventorySystem] Tried to add ItemId.None.");
                return false;
            }

            // Stackable resources (Wood, Medkit) can always increment; unique quest items add once via AddItem.
            if (!IsStackable(id) && HasItem(id))
            {
                return false;
            }

            return AddItemAmount(id, 1);
        }

        public bool AddItemAmount(ItemId id, int amount)
        {
            if (id == ItemId.None || amount <= 0)
            {
                return false;
            }

            int next = GetCount(id) + amount;
            itemCounts[id] = next;
            ownedItems.Add(id);

            OnItemAdded?.Invoke(id);
            OnInventoryChanged?.Invoke();
            Debug.Log($"[InventorySystem] Collected: {id} (total {next})");
            return true;
        }

        public bool RemoveItem(ItemId id)
        {
            return RemoveItemAmount(id, 1);
        }

        public bool RemoveItemAmount(ItemId id, int amount)
        {
            if (id == ItemId.None || amount <= 0) return false;

            int current = GetCount(id);
            if (current < amount) return false;

            int next = current - amount;
            if (next <= 0)
            {
                itemCounts.Remove(id);
                ownedItems.Remove(id);
            }
            else
            {
                itemCounts[id] = next;
            }

            OnItemRemoved?.Invoke(id);
            OnInventoryChanged?.Invoke();
            Debug.Log($"[InventorySystem] Removed: {id} x{amount}");
            return true;
        }

        public void ClearAll()
        {
            if (itemCounts.Count == 0) return;
            itemCounts.Clear();
            ownedItems.Clear();
            OnInventoryChanged?.Invoke();
        }
    }
}
