using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Gently drifts 3D sky clouds across the island horizon offline.
    /// </summary>
    public class CloudDrifter : MonoBehaviour
    {
        [SerializeField] private float driftSpeed = 1.6f;
        [SerializeField] private float wrapHalfSpan = 240f;

        public void Configure(float speed, float halfSpan)
        {
            driftSpeed = speed;
            wrapHalfSpan = halfSpan;
        }

        private void Update()
        {
            Vector3 p = transform.position;
            p.x += driftSpeed * Time.deltaTime;
            if (p.x > wrapHalfSpan)
            {
                p.x = -wrapHalfSpan;
            }
            transform.position = p;
        }
    }
}
