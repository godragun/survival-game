using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Lightweight offline fish school for lagoon travel. Uses Low Poly Fish / NVBoids fish visuals
    /// without requiring the full NVBoids controller (keeps Unity 6 URP compile clean).
    /// </summary>
    public class SeaFishSchool : MonoBehaviour
    {
        [SerializeField] private Transform[] fish;
        [SerializeField] private float swimSpeed = 1.8f;
        [SerializeField] private float turnSpeed = 2.4f;
        [SerializeField] private float bobAmp = 0.10f;
        [SerializeField] private Vector3 wanderCenter;
        [SerializeField] private float wanderRadius = 10f;

        private Vector3[] targets;
        private float[] phases;

        public void Configure(Transform[] fishRoots, Vector3 center, float radius, float speed)
        {
            fish = fishRoots;
            wanderCenter = center;
            wanderRadius = Mathf.Max(3f, radius);
            swimSpeed = Mathf.Max(0.4f, speed);
            Cache();
        }

        private void Awake()
        {
            if (fish == null || fish.Length == 0)
            {
                var list = new System.Collections.Generic.List<Transform>();
                for (int i = 0; i < transform.childCount; i++)
                {
                    list.Add(transform.GetChild(i));
                }

                fish = list.ToArray();
            }

            if (wanderCenter == Vector3.zero)
            {
                wanderCenter = transform.position;
            }

            Cache();
        }

        private void Cache()
        {
            if (fish == null) return;
            targets = new Vector3[fish.Length];
            phases = new float[fish.Length];
            for (int i = 0; i < fish.Length; i++)
            {
                phases[i] = Random.Range(0f, Mathf.PI * 2f);
                targets[i] = RandomPoint();
            }
        }

        private void Update()
        {
            if (fish == null) return;

            for (int i = 0; i < fish.Length; i++)
            {
                Transform f = fish[i];
                if (f == null) continue;

                Vector3 to = targets[i] - f.position;
                if (to.sqrMagnitude < 0.35f)
                {
                    targets[i] = RandomPoint();
                    to = targets[i] - f.position;
                }

                Vector3 dir = to.normalized;
                if (dir.sqrMagnitude > 0.001f)
                {
                    Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
                    f.rotation = Quaternion.Slerp(f.rotation, look, turnSpeed * Time.deltaTime);
                }

                float speed = swimSpeed * (0.75f + 0.35f * Mathf.Sin(Time.time * 1.4f + phases[i]));
                f.position += f.forward * speed * Time.deltaTime;

                Vector3 p = f.position;
                p.y = wanderCenter.y + Mathf.Sin(Time.time * 2.1f + phases[i]) * bobAmp;
                f.position = p;
            }
        }

        private Vector3 RandomPoint()
        {
            Vector2 xz = Random.insideUnitCircle * wanderRadius;
            return wanderCenter + new Vector3(xz.x, Random.Range(-bobAmp, bobAmp), xz.y);
        }
    }
}
