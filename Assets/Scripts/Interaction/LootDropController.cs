using System.Collections.Generic;
using UnityEngine;

namespace Gamora.LastSignal
{
    public enum CrateCategory
    {
        OrdinaryWooden = 0,
        MilitarySupply = 1,
        ElectricalComponent = 2,
        Medical = 3,
        RareLoot = 4
    }

    public struct CrateLootEntry
    {
        public ItemId item;
        public int minAmount;
        public int maxAmount;
        public int weight;
    }

    /// <summary>
    /// Weighted randomized loot table roller for multi-tier breakable supply crates.
    /// Guarantees quest items are preserved while adding randomized survival/weapon loot.
    /// </summary>
    public static class LootDropController
    {
        public static List<(ItemId item, int count)> RollCategoryLoot(CrateCategory category, InventorySystem inv)
        {
            var results = new List<(ItemId, int)>();
            CrateLootEntry[] pool = GetPool(category);
            if (pool == null || pool.Length == 0) return results;

            int rolls = category == CrateCategory.RareLoot ? 3 : (category == CrateCategory.MilitarySupply ? 2 : 1);
            int totalWeight = 0;
            for (int i = 0; i < pool.Length; i++) totalWeight += pool[i].weight;

            for (int r = 0; r < rolls; r++)
            {
                int pick = Random.Range(0, Mathf.Max(1, totalWeight));
                int acc = 0;
                for (int i = 0; i < pool.Length; i++)
                {
                    acc += pool[i].weight;
                    if (pick < acc)
                    {
                        CrateLootEntry e = pool[i];
                        if (!InventorySystem.IsStackable(e.item) && inv != null && inv.HasItem(e.item))
                        {
                            results.Add((ItemId.ScrapMetal, Random.Range(1, 3)));
                            break;
                        }
                        int qty = Random.Range(e.minAmount, e.maxAmount + 1);
                        if (qty > 0) results.Add((e.item, qty));
                        break;
                    }
                }
            }

            return results;
        }

        private static CrateLootEntry[] GetPool(CrateCategory category) => category switch
        {
            CrateCategory.MilitarySupply => new[]
            {
                new CrateLootEntry { item = ItemId.RifleAmmo, minAmount = 4, maxAmount = 8, weight = 34 },
                new CrateLootEntry { item = ItemId.ScrapMetal, minAmount = 2, maxAmount = 3, weight = 26 },
                new CrateLootEntry { item = ItemId.WeaponBarrel, minAmount = 1, maxAmount = 1, weight = 12 },
                new CrateLootEntry { item = ItemId.TriggerAssembly, minAmount = 1, maxAmount = 1, weight = 12 },
                new CrateLootEntry { item = ItemId.Coin, minAmount = 14, maxAmount = 28, weight = 16 }
            },
            CrateCategory.ElectricalComponent => new[]
            {
                new CrateLootEntry { item = ItemId.ScrapMetal, minAmount = 2, maxAmount = 4, weight = 38 },
                new CrateLootEntry { item = ItemId.CableConnector, minAmount = 1, maxAmount = 1, weight = 20 },
                new CrateLootEntry { item = ItemId.IronOre, minAmount = 1, maxAmount = 2, weight = 22 },
                new CrateLootEntry { item = ItemId.Coin, minAmount = 12, maxAmount = 24, weight = 20 }
            },
            CrateCategory.Medical => new[]
            {
                new CrateLootEntry { item = ItemId.Medkit, minAmount = 1, maxAmount = 2, weight = 55 },
                new CrateLootEntry { item = ItemId.CookedFish, minAmount = 1, maxAmount = 2, weight = 25 },
                new CrateLootEntry { item = ItemId.Mango, minAmount = 1, maxAmount = 2, weight = 20 }
            },
            CrateCategory.RareLoot => new[]
            {
                new CrateLootEntry { item = ItemId.Coin, minAmount = 25, maxAmount = 50, weight = 28 },
                new CrateLootEntry { item = ItemId.RifleAmmo, minAmount = 6, maxAmount = 12, weight = 24 },
                new CrateLootEntry { item = ItemId.Emerald, minAmount = 1, maxAmount = 2, weight = 18 },
                new CrateLootEntry { item = ItemId.WeaponBarrel, minAmount = 1, maxAmount = 1, weight = 15 },
                new CrateLootEntry { item = ItemId.TriggerAssembly, minAmount = 1, maxAmount = 1, weight = 15 }
            },
            _ => new[] // OrdinaryWooden
            {
                new CrateLootEntry { item = ItemId.Wood, minAmount = 1, maxAmount = 3, weight = 36 },
                new CrateLootEntry { item = ItemId.ScrapMetal, minAmount = 1, maxAmount = 2, weight = 26 },
                new CrateLootEntry { item = ItemId.Mango, minAmount = 1, maxAmount = 2, weight = 20 },
                new CrateLootEntry { item = ItemId.Coin, minAmount = 8, maxAmount = 16, weight = 18 }
            }
        };
    }
}
