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
            float baseAngle = Random.Range(0f, Mathf.PI * 2f);
            var spawnedPositions = new System.Collections.Generic.List<Vector3>();

            for (int i = 0; i < zombieCount; i++)
            {
                Vector3 pos = transform.position;
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    float angle = baseAngle + (i / (float)Mathf.Max(1, zombieCount)) * Mathf.PI * 2f + Random.Range(-0.55f, 0.55f);
                    float dist = Random.Range(2.4f, Mathf.Max(3.2f, zoneRadius * 0.62f));
                    Vector3 candidate = transform.position + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                    candidate.y = SampleGroundHeight(candidate);
                    if (candidate.y < 0.25f) continue;

                    bool tooClose = false;
                    for (int p = 0; p < spawnedPositions.Count; p++)
                    {
                        if ((spawnedPositions[p] - candidate).sqrMagnitude < 4.5f)
                        {
                            tooClose = true;
                            break;
                        }
                    }

                    if (!tooClose || attempt == 11)
                    {
                        pos = candidate;
                        break;
                    }
                }

                spawnedPositions.Add(pos);
                bool isBrute = i == 0 && zombieCount >= 2;
                // Occasional extra shambler speed variance for encounter pacing
                bool isRunner = !isBrute && Random.value < 0.28f;
                GameObject go = new GameObject(isBrute
                    ? $"ZombieBrute_{zoneLabel}_{i + 1}"
                    : (isRunner ? $"ZombieRunner_{zoneLabel}_{i + 1}" : $"Zombie_{zoneLabel}_{i + 1}"));
                go.transform.SetParent(transform, true);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                ZombieEnemy enemy = go.AddComponent<ZombieEnemy>();
                ItemId drop = isBrute || (i % 2 == 0) ? ItemId.Medkit : ItemId.Wood;
                float healthMul = isBrute ? 1.45f : Random.Range(0.90f, 1.10f);
                float speedMul = isBrute ? 0.90f : (isRunner ? Random.Range(1.18f, 1.32f) : Random.Range(0.95f, 1.12f));
                float scaleMul = isBrute ? 1.12f : (isRunner ? Random.Range(0.92f, 0.98f) : Random.Range(0.95f, 1.04f));
                enemy.ConfigureZone(
                    pos,
                    transform.position,
                    zoneRadius,
                    aggroRadius * Random.Range(0.92f, 1.08f),
                    drop,
                    prefab,
                    healthMultiplier: healthMul,
                    speedMultiplier: speedMul,
                    scaleMultiplier: scaleMul);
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
