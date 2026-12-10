using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Zone & Dungeon room spawner for grounded ZombieEnemy instances
    /// using the FREE Zombie Male AAB URP prefab when available.
    /// Uses shuffled stratified room slots for indoor dungeons so zombies always spawn
    /// cleanly separated in randomized room coordinates rather than stacking on top of each other.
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
        [SerializeField] private bool indoorDungeonZone = false;
        [SerializeField] private float dungeonHalfWidth = 5.5f;
        [SerializeField] private float dungeonHalfDepth = 7.5f;

        public void SetIndoorDungeonMode(bool indoor) => indoorDungeonZone = indoor;

        public void ConfigureDungeonRoom(string label, float halfW, float halfD, float aggroRad, int count, GameObject visualPrefab = null)
        {
            indoorDungeonZone = true;
            dungeonHalfWidth = Mathf.Max(2.5f, halfW);
            dungeonHalfDepth = Mathf.Max(3.0f, halfD);
            Configure(label, Mathf.Max(halfW, halfD) + 1.5f, aggroRad, count, visualPrefab, spawnImmediately: false);
        }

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
            var spawnedPositions = new List<Vector3>();
            List<Vector3> dungeonPool = indoorDungeonZone ? BuildRandomizedDungeonSlots(zombieCount) : null;

            for (int i = 0; i < zombieCount; i++)
            {
                Vector3 pos = (dungeonPool != null && i < dungeonPool.Count)
                    ? dungeonPool[i]
                    : FindClearSpawnPosition(baseAngle, i, spawnedPositions);
                spawnedPositions.Add(pos);

                bool isBrute = i == 0 && zombieCount >= 2;
                bool isRunner = !isBrute && Random.value < 0.30f;
                GameObject go = new GameObject(isBrute
                    ? $"ZombieBrute_{zoneLabel}_{i + 1}"
                    : (isRunner ? $"ZombieRunner_{zoneLabel}_{i + 1}" : $"Zombie_{zoneLabel}_{i + 1}"));
                go.SetActive(false);
                go.transform.SetParent(transform, true);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                ZombieEnemy enemy = go.AddComponent<ZombieEnemy>();
                enemy.SetIndoorGroundRaycast(indoorDungeonZone);

                ItemId drop = isBrute || (i % 2 == 0) ? ItemId.Medkit : (indoorDungeonZone ? ItemId.RifleAmmo : ItemId.Wood);
                float healthMul = isBrute ? 1.45f : Random.Range(0.90f, 1.12f);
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
                go.SetActive(true);
            }
        }

        private List<Vector3> BuildRandomizedDungeonSlots(int count)
        {
            var chosen = new List<Vector3>(count);
            float safeW = Mathf.Max(2.0f, dungeonHalfWidth - 1.4f);
            float safeD = Mathf.Max(2.2f, dungeonHalfDepth - 1.4f);

            // Generate a clean grid of distinct cells across the dungeon room, shuffle randomly, then sample floor Y.
            int cols = safeW >= 6.0f ? 3 : 2;
            int rows = Mathf.Max(2, Mathf.CeilToInt((float)count / cols) + 1);
            var candidates = new List<Vector3>(cols * rows);

            for (int r = 0; r < rows; r++)
            {
                float tz = rows == 1 ? 0.5f : (r + 0.5f) / rows;
                float baseZ = Mathf.Lerp(-safeD, safeD, tz);
                for (int c = 0; c < cols; c++)
                {
                    float tx = cols == 1 ? 0.5f : (c + 0.5f) / cols;
                    float baseX = Mathf.Lerp(-safeW, safeW, tx);
                    float jx = Random.Range(-safeW / (cols * 2.5f), safeW / (cols * 2.5f));
                    float jz = Random.Range(-safeD / (rows * 2.5f), safeD / (rows * 2.5f));
                    Vector3 cand = transform.position + new Vector3(
                        Mathf.Clamp(baseX + jx, -safeW, safeW),
                        0f,
                        Mathf.Clamp(baseZ + jz, -safeD, safeD));
                    cand.y = SampleGroundHeight(cand);
                    candidates.Add(cand);
                }
            }

            // Fisher-Yates shuffle so zombie placement varies every run without stacking
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                Vector3 tmp = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = tmp;
            }

            for (int i = 0; i < candidates.Count && chosen.Count < count; i++)
            {
                Vector3 cand = candidates[i];
                if (IsObstacleAtSpawn(cand)) continue;
                bool tooClose = false;
                for (int k = 0; k < chosen.Count; k++)
                {
                    if ((chosen[k] - cand).sqrMagnitude < 7.8f) // >= 2.8m apart
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (!tooClose) chosen.Add(cand);
            }

            // Guarantee exact count using remaining well-spaced grid cells if obstacles pruned some
            for (int i = 0; i < candidates.Count && chosen.Count < count; i++)
            {
                bool alreadyUsed = false;
                for (int k = 0; k < chosen.Count; k++)
                {
                    if ((chosen[k] - candidates[i]).sqrMagnitude < 4.0f) { alreadyUsed = true; break; }
                }
                if (!alreadyUsed) chosen.Add(candidates[i]);
            }

            return chosen;
        }

        private Vector3 FindClearSpawnPosition(float baseAngle, int slotIndex, List<Vector3> occupied)
        {
            float goldenStep = 2.399963f;
            Vector3 bestFallback = transform.position + new Vector3(Mathf.Cos(slotIndex * 2.1f) * 3.0f, 0f, Mathf.Sin(slotIndex * 2.1f) * 3.0f);
            float bestMinSep = -1f;

            for (int attempt = 0; attempt < 36; attempt++)
            {
                float angle = baseAngle + (slotIndex * 2.1f) + attempt * goldenStep + Random.Range(-0.25f, 0.25f);
                float ringT = Mathf.Clamp01(0.24f + (attempt % 6) * 0.12f);
                float dist = Mathf.Lerp(2.2f, Mathf.Max(3.5f, zoneRadius * 0.85f), ringT);

                Vector3 candidate = transform.position + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                candidate.y = SampleGroundHeight(candidate);
                if (!indoorDungeonZone && candidate.y < 0.45f) continue;

                if (IsObstacleAtSpawn(candidate)) continue;

                float nearestSq = float.MaxValue;
                for (int p = 0; p < occupied.Count; p++)
                {
                    float sq = (occupied[p] - candidate).sqrMagnitude;
                    if (sq < nearestSq) nearestSq = sq;
                }

                if (nearestSq >= 9.0f) return candidate;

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
                0.80f,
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

        private float SampleGroundHeight(Vector3 pos)
        {
            if (indoorDungeonZone)
            {
                RaycastHit[] hits = Physics.RaycastAll(pos + Vector3.up * 2.0f, Vector3.down, 8.0f, ~0, QueryTriggerInteraction.Ignore);
                float bestY = float.MinValue;
                bool found = false;
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider c = hits[i].collider;
                    if (c == null || c.GetComponentInParent<ZombieEnemy>() != null || c.GetComponentInParent<FirstPersonPlayerController>() != null) continue;
                    if (!found || hits[i].point.y > bestY)
                    {
                        bestY = hits[i].point.y;
                        found = true;
                    }
                }
                return found ? bestY : pos.y;
            }

            Terrain t = Terrain.activeTerrain;
            if (t != null) return t.SampleHeight(pos) + t.transform.position.y;
            if (Physics.Raycast(pos + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 18f, ~0, QueryTriggerInteraction.Ignore))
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
