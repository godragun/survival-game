using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Author-friendly quarantine pocket spawner. Spawns grounded ZombieEnemy instances
    /// using the FREE Zombie Male AAB URP prefab when available, constrained cleanly to zoneRadius.
    /// Includes Brute + Shambler variants for tense Quarantine encounters.
    /// </summary>
    public class ZombieZoneSpawner : MonoBehaviour
    {
        [Header("Visual Prefab")]
        [SerializeField] private GameObject zombieVisualPrefab;

        [Header("Zone Config")]
        [SerializeField] private string zoneLabel = "Infected Quarantine Zone";
        [SerializeField] private float zoneRadius = 11f;
        [SerializeField] private float aggroRadius = 9.5f;
        [SerializeField] private int zombieCount = 3;
        [SerializeField] private bool spawnOnAwake = true;

        private void Awake()
        {
            if (spawnOnAwake && transform.childCount == 0)
            {
                SpawnNow();
            }
        }

        public void Configure(string label, float zoneRad, float aggroRad, int count, GameObject visualPrefab = null, bool spawnImmediately = false)
        {
            zoneLabel = label;
            zoneRadius = Mathf.Max(7f, zoneRad);
            aggroRadius = Mathf.Clamp(aggroRad, 5f, zoneRadius + 1.5f);
            zombieCount = Mathf.Clamp(count, 1, 12);
            if (visualPrefab != null)
            {
                zombieVisualPrefab = visualPrefab;
            }
            spawnOnAwake = !spawnImmediately;

            if (spawnImmediately)
            {
                SpawnNow();
            }
        }

        public void SpawnNow()
        {
            GameObject prefab = zombieVisualPrefab;
#if UNITY_EDITOR
            if (prefab == null)
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZombieEnemy.DefaultZombiePrefabPath);
            }
#endif
            for (int i = 0; i < zombieCount; i++)
            {
                float angle = (i / (float)Mathf.Max(1, zombieCount)) * Mathf.PI * 2f;
                float dist = Mathf.Min(zoneRadius * 0.52f, 3.8f + (i % 3) * 1.9f);
                Vector3 pos = transform.position + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                pos.y = SampleGroundHeight(pos);

                bool isBrute = i == 0 && zombieCount >= 2;
                GameObject go = new GameObject(isBrute ? $"ZombieBrute_{zoneLabel}_{i + 1}" : $"Zombie_{zoneLabel}_{i + 1}");
                go.transform.SetParent(transform, true);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, i * 110f, 0f);

                ZombieEnemy enemy = go.AddComponent<ZombieEnemy>();
                ItemId drop = isBrute || (i % 2 == 0) ? ItemId.Medkit : ItemId.Wood;
                enemy.ConfigureZone(
                    pos,
                    transform.position,
                    zoneRadius,
                    aggroRadius,
                    drop,
                    prefab,
                    healthMultiplier: isBrute ? 1.45f : 1.0f,
                    speedMultiplier: isBrute ? 0.90f : 1.06f,
                    scaleMultiplier: isBrute ? 1.12f : 0.98f);
            }
        }

        private static float SampleGroundHeight(Vector3 pos)
        {
            Terrain t = Terrain.activeTerrain;
            if (t != null)
            {
                return t.SampleHeight(pos) + t.transform.position.y;
            }

            if (Physics.Raycast(pos + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 18f))
            {
                return hit.point.y;
            }

            return pos.y;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.95f, 0.25f, 0.18f, 0.55f);
            Gizmos.DrawWireSphere(transform.position, zoneRadius);
            Gizmos.color = new Color(1f, 0.72f, 0.2f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, aggroRadius);
        }
    }
}
