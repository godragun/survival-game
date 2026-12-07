using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Author-friendly quarantine pocket spawner. Spawns grounded ZombieEnemy instances constrained
    /// to zoneRadius so starting beaches and objective stations remain fair and predictable.
    /// </summary>
    public class ZombieZoneSpawner : MonoBehaviour
    {
        [Header("Zone Config")]
        [SerializeField] private string zoneLabel = "Infected Quarantine Zone";
        [SerializeField] private float zoneRadius = 22f;
        [SerializeField] private float aggroRadius = 14.5f;
        [SerializeField] private int zombieCount = 4;
        [SerializeField] private bool spawnOnAwake = true;

        private void Awake()
        {
            if (spawnOnAwake && transform.childCount == 0)
            {
                SpawnNow();
            }
        }

        public void Configure(string label, float zoneRad, float aggroRad, int count, bool spawnImmediately = false)
        {
            zoneLabel = label;
            zoneRadius = Mathf.Max(8f, zoneRad);
            aggroRadius = Mathf.Clamp(aggroRad, 6f, zoneRadius + 2f);
            zombieCount = Mathf.Clamp(count, 1, 12);
            spawnOnAwake = !spawnImmediately;

            if (spawnImmediately)
            {
                SpawnNow();
            }
        }

        public void SpawnNow()
        {
            for (int i = 0; i < zombieCount; i++)
            {
                float angle = (i / (float)Mathf.Max(1, zombieCount)) * Mathf.PI * 2f;
                float dist = Mathf.Min(zoneRadius * 0.55f, 5.5f + (i % 3) * 2.5f);
                Vector3 pos = transform.position + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                pos.y = SampleGroundHeight(pos);

                GameObject go = new GameObject($"Zombie_{zoneLabel}_{i + 1}");
                go.transform.SetParent(transform, true);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, i * 85f, 0f);

                ZombieEnemy enemy = go.AddComponent<ZombieEnemy>();
                ItemId drop = (i % 2 == 0) ? ItemId.Medkit : ItemId.Wood;
                enemy.ConfigureZone(pos, transform.position, zoneRadius, aggroRadius, drop);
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
