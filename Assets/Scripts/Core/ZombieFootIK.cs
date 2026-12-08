using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Lightweight two-bone foot IK for infected on uneven terrain.
    /// Raycasts from hips, bends calves so feet plant without floating.
    /// </summary>
    public class ZombieFootIK : MonoBehaviour
    {
        [SerializeField] private Transform thighL;
        [SerializeField] private Transform calfL;
        [SerializeField] private Transform thighR;
        [SerializeField] private Transform calfR;
        [SerializeField] private float rayLength = 1.35f;
        [SerializeField] private float footOffset = 0.06f;
        [SerializeField] private float blendSpeed = 10f;
        [SerializeField] private LayerMask groundMask = ~0;

        private float bendL;
        private float bendR;
        private bool ready;

        public void Bind(Transform thighLeft, Transform calfLeft, Transform thighRight, Transform calfRight)
        {
            thighL = thighLeft;
            calfL = calfLeft;
            thighR = thighRight;
            calfR = calfRight;
            ready = thighL != null && calfL != null && thighR != null && calfR != null;
            enabled = ready;
        }

        private void LateUpdate()
        {
            if (!ready || !enabled) return;

            ZombieEnemy owner = GetComponentInParent<ZombieEnemy>();
            if (owner != null && owner.IsDead) return;

            bendL = Mathf.Lerp(bendL, SampleBend(thighL), Time.deltaTime * blendSpeed);
            bendR = Mathf.Lerp(bendR, SampleBend(thighR), Time.deltaTime * blendSpeed);

            ApplyCalfBend(calfL, bendL);
            ApplyCalfBend(calfR, bendR);
        }

        private float SampleBend(Transform thigh)
        {
            if (thigh == null) return 0f;
            Vector3 origin = thigh.position + Vector3.up * 0.15f;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayLength, groundMask, QueryTriggerInteraction.Ignore))
            {
                return 0f;
            }

            float gap = hit.distance - footOffset;
            // Extra knee bend when foot would penetrate / float above ground
            return Mathf.Clamp((0.55f - gap) * 55f, 0f, 38f);
        }

        private static void ApplyCalfBend(Transform calf, float extraDeg)
        {
            if (calf == null || extraDeg < 0.05f) return;
            calf.localRotation = calf.localRotation * Quaternion.Euler(extraDeg, 0f, 0f);
        }
    }
}
