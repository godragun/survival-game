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
                Vector3 pos = FindClearSpawnPosition(baseAngle, i, spawnedPositions);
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

        private Vector3 FindClearSpawnPosition(float baseAngle, int slotIndex, System.Collections.Generic.List<Vector3> occupied)
        {
            float goldenStep = 2.399963f; // Golden angle avoids radial clumping
            Vector3 bestFallback = transform.position;
            float bestMinSep = -1f;

            for (int attempt = 0; attempt < 36; attempt++)
            {
                float angle = baseAngle + (slotIndex * 2.1f) + attempt * goldenStep + Random.Range(-0.25f, 0.25f);
                float ringT = Mathf.Clamp01(0.24f + (attempt % 6) * 0.12f);
                float dist = Mathf.Lerp(2.0f, Mathf.Max(3.5f, zoneRadius * 0.85f), ringT);

                Vector3 candidate = transform.position + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                candidate.y = SampleGroundHeight(candidate);
                if (candidate.y < 0.45f) continue;

                // Ensure no house, barrel, tree, crate, rock, or collider blocks this spot
                if (IsObstacleAtSpawn(candidate)) continue;

                float nearestSq = float.MaxValue;
                for (int p = 0; p < occupied.Count; p++)
                {
                    float sq = (occupied[p] - candidate).sqrMagnitude;
                    if (sq < nearestSq) nearestSq = sq;
                }

                if (nearestSq >= 9.0f) // >= 3.0m between zombies
                {
                    return candidate;
                }

                if (nearestSq > bestMinSep)
                {
                    bestMinSep = nearestSq;
                    bestFallback = candidate;
                }
            }

            bestFallback.y = SampleGroundHeight(bestFallback);
            return bestFallback;
        }

        private static bool IsObstacleAtSpawn(Vector3 worldPos)
        {
            Collider[] hits = Physics.OverlapCapsule(
                worldPos + Vector3.up * 0.65f,
                worldPos + Vector3.up * 1.75f,
                0.92f,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i];
                if (c == null || c is TerrainCollider) continue;
                if (c.GetComponentInParent<ZombieEnemy>() != null) continue;
                if (c.GetComponentInParent<FirstPersonPlayerController>() != null) continue;
                return true;
            }

            return false;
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
