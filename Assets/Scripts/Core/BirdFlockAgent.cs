using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Simple soaring tropical bird flock agent with gentle wing flap and circular island patrol.
    /// </summary>
    public class BirdFlockAgent : MonoBehaviour
    {
        [SerializeField] private Vector3 orbitCenter = Vector3.zero;
        [SerializeField] private float orbitRadius = 22f;
        [SerializeField] private float orbitHeight = 18f;
        [SerializeField] private float angularSpeed = 0.35f;
        [SerializeField] private float phaseOffset = 0f;
        [SerializeField] private Transform leftWing;
        [SerializeField] private Transform rightWing;
        [SerializeField] private float flapSpeed = 6.5f;

        private float angle;

        public void Configure(Vector3 center, float radius, float height, float speed, float phase, Transform lWing, Transform rWing)
        {
            orbitCenter = center;
            orbitRadius = radius;
            orbitHeight = height;
            angularSpeed = speed;
            phaseOffset = phase;
            leftWing = lWing;
            rightWing = rWing;
            angle = phase;
        }

        private void Update()
        {
            angle += angularSpeed * Time.deltaTime;
            float x = orbitCenter.x + Mathf.Cos(angle) * orbitRadius;
            float z = orbitCenter.z + Mathf.Sin(angle) * orbitRadius;
            float y = orbitHeight + Mathf.Sin(angle * 2f + phaseOffset) * 1.4f;

            Vector3 nextPos = new Vector3(x, y, z);
            Vector3 moveDir = nextPos - transform.position;
            if (moveDir.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(moveDir.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, -12f);
            }

            transform.position = nextPos;

            float flap = Mathf.Sin(Time.time * flapSpeed + phaseOffset) * 26f;
            if (leftWing != null) leftWing.localRotation = Quaternion.Euler(0f, 0f, flap);
            if (rightWing != null) rightWing.localRotation = Quaternion.Euler(0f, 0f, -flap);
        }
    }
}
