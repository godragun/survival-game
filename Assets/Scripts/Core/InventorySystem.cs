using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Simple offline inventory that tracks collected ItemIds (no UI slots required).
    /// Attach to the Player. CollectibleItem and puzzles query this component.
    /// </summary>
    public class InventorySystem : MonoBehaviour
    {
        [Header("Starting Items (optional)")]
        [SerializeField] private List<ItemId> startingItems = new List<ItemId>();

        private readonly HashSet<ItemId> ownedItems = new HashSet<ItemId>();

        /// <summary>Fired when an item is newly added. Arg: item id.</summary>
        public event Action<ItemId> OnItemAdded;

        /// <summary>Fired when an item is removed. Arg: item id.</summary>
        public event Action<ItemId> OnItemRemoved;

        /// <summary>Fired after any change; useful for HUD refresh.</summary>
        public event Action OnInventoryChanged;

        public IReadOnlyCollection<ItemId> Items => ownedItems;

        private void Awake()
        {
            ownedItems.Clear();

            if (startingItems == null)
            {
                return;
            }

            for (int i = 0; i < startingItems.Count; i++)
            {
                ItemId id = startingItems[i];
                if (id != ItemId.None)
                {
                    ownedItems.Add(id);
                }
            }
        }

        public bool HasItem(ItemId id)
        {
            if (id == ItemId.None)
            {
                return false;
            }

            return ownedItems.Contains(id);
        }

        public bool HasAll(IEnumerable<ItemId> required)
        {
            if (required == null)
            {
                return true;
            }

            foreach (ItemId id in required)
            {
                if (id == ItemId.None)
                {
                    continue;
                }

                if (!ownedItems.Contains(id))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Adds an item if not already owned. Returns true when newly added.
        /// </summary>
        public bool AddItem(ItemId id)
        {
            if (id == ItemId.None)
            {
                Debug.LogWarning("[InventorySystem] Tried to add ItemId.None.");
                return false;
            }

            if (!ownedItems.Add(id))
            {
                return false;
            }

            OnItemAdded?.Invoke(id);
            OnInventoryChanged?.Invoke();
            Debug.Log($"[InventorySystem] Collected: {id}");
            return true;
        }

        /// <summary>
        /// Removes an item if owned. Returns true when removed.
        /// Useful later for consuming a Fuse / PowerCell at the radio.
        /// </summary>
        public bool RemoveItem(ItemId id)
        {
            if (id == ItemId.None || !ownedItems.Remove(id))
            {
                return false;
            }

            OnItemRemoved?.Invoke(id);
            OnInventoryChanged?.Invoke();
            Debug.Log($"[InventorySystem] Removed: {id}");
            return true;
        }

        public void ClearAll()
        {
            if (ownedItems.Count == 0)
            {
                return;
            }

            ownedItems.Clear();
            OnInventoryChanged?.Invoke();
        }
    }
}
