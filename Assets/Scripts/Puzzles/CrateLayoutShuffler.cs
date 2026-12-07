using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Shuffles designated WoodenCrateInteractable spawns across curated, terrain-grounded sockets
    /// on each run so replay playthroughs feel fresh while preserving reachability and anti-overlap safety.
    /// </summary>
    public class CrateLayoutShuffler : MonoBehaviour
    {
        [Serializable]
        public struct CrateSocket
        {
            public Vector3 position;
            public float yaw;
        }

        [Header("West Beach Group (Fuse / PowerCell)")]
        [SerializeField] private WoodenCrateInteractable[] westCrates = Array.Empty<WoodenCrateInteractable>();
        [SerializeField] private CrateSocket[] westSockets = Array.Empty<CrateSocket>();

        [Header("East Ruins Group (RadioModule / Supply)")]
        [SerializeField] private WoodenCrateInteractable[] eastCrates = Array.Empty<WoodenCrateInteractable>();
        [SerializeField] private CrateSocket[] eastSockets = Array.Empty<CrateSocket>();

        [SerializeField] private bool shuffleOnAwake = true;

        public void Configure(
            WoodenCrateInteractable[] west,
            CrateSocket[] westPool,
            WoodenCrateInteractable[] east,
            CrateSocket[] eastPool)
        {
            westCrates = west ?? Array.Empty<WoodenCrateInteractable>();
            westSockets = westPool ?? Array.Empty<CrateSocket>();
            eastCrates = east ?? Array.Empty<WoodenCrateInteractable>();
            eastSockets = eastPool ?? Array.Empty<CrateSocket>();
        }

        private void Awake()
        {
            if (!shuffleOnAwake) return;

            ApplyShuffledGroup(westCrates, westSockets, isWest: true);
            ApplyShuffledGroup(eastCrates, eastSockets, isWest: false);
        }

        private static void ApplyShuffledGroup(WoodenCrateInteractable[] crates, CrateSocket[] sockets, bool isWest)
        {
            if (crates == null || sockets == null || crates.Length == 0 || sockets.Length < crates.Length)
            {
                return;
            }

            List<CrateSocket> pool = new List<CrateSocket>(sockets);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int swap = UnityEngine.Random.Range(0, i + 1);
                (pool[i], pool[swap]) = (pool[swap], pool[i]);
            }

            Terrain t = Terrain.activeTerrain;
            for (int i = 0; i < crates.Length; i++)
            {
                WoodenCrateInteractable crate = crates[i];
                if (crate == null) continue;

                CrateSocket chosen = pool[i];
                float y = t != null
                    ? t.SampleHeight(chosen.position) + t.transform.position.y
                    : chosen.position.y;

                // Keep base flush on terrain using the crate collider bottom offset
                float deltaY = y - crate.transform.position.y;
                BoxCollider col = crate.GetComponent<BoxCollider>();
                if (col != null)
                {
                    float currentBottomWorld = crate.transform.TransformPoint(col.center).y - col.size.y * 0.5f * crate.transform.lossyScale.y;
                    deltaY = y - currentBottomWorld - 0.01f;
                }

                crate.transform.position = new Vector3(chosen.position.x, crate.transform.position.y + deltaY, chosen.position.z);
                crate.transform.rotation = Quaternion.Euler(0f, chosen.yaw, 0f);

                // Subtle replay loot bonus variation (+0..1 bonus Wood or Medkit on east caches)
                if (!isWest)
                {
                    crate.AddBonusLoot(woodExtra: UnityEngine.Random.Range(0, 2), medkitExtra: UnityEngine.Random.Range(0, 2));
                }
                else if (UnityEngine.Random.value < 0.5f)
                {
                    crate.AddBonusLoot(woodExtra: 1, medkitExtra: 0);
                }
            }
        }
    }
}
