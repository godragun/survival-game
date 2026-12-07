using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Simple first-person inverse-kinematics-style viewmodel settle:
    /// sword gently tracks look pitch and softens vertical camera motion.
    /// </summary>
    public class SwordViewmodelIK : MonoBehaviour
    {
        [SerializeField] private Transform swordPivot;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private float pitchFollow = 0.18f;
        [SerializeField] private float settleSpeed = 12f;

        private Vector3 restLocalPos;
        private Quaternion restLocalRot;
        private Vector3 smoothedPos;
        private Quaternion smoothedRot;
        private bool cached;

        public void Bind(Transform pivot, Transform camPivot)
        {
            swordPivot = pivot;
            cameraPivot = camPivot;
            CacheRest();
        }

        private void CacheRest()
        {
            if (swordPivot == null) return;
            restLocalPos = swordPivot.localPosition;
            restLocalRot = swordPivot.localRotation;
            smoothedPos = restLocalPos;
            smoothedRot = restLocalRot;
            cached = true;
        }

        private void LateUpdate()
        {
            if (!cached || swordPivot == null || !swordPivot.gameObject.activeInHierarchy) return;

            SurvivalSwordController sword = swordPivot.GetComponentInParent<SurvivalSwordController>();
            if (sword != null && (sword.IsSwinging || !sword.HasSword)) return;

            float pitch = 0f;
            if (cameraPivot != null)
            {
                pitch = cameraPivot.localEulerAngles.x;
                if (pitch > 180f) pitch -= 360f;
            }

            Vector3 targetPos = restLocalPos + new Vector3(0f, -pitch * 0.0018f * pitchFollow, pitch * 0.0012f * pitchFollow);
            Quaternion targetRot = restLocalRot * Quaternion.Euler(pitch * pitchFollow * 0.35f, 0f, 0f);

            smoothedPos = Vector3.Lerp(smoothedPos, targetPos, Time.deltaTime * settleSpeed);
            smoothedRot = Quaternion.Slerp(smoothedRot, targetRot, Time.deltaTime * settleSpeed);

            // Only nudge if SurvivalSwordController left the pivot near rest
            if ((swordPivot.localPosition - restLocalPos).sqrMagnitude < 0.0025f)
            {
                swordPivot.localPosition = smoothedPos;
                swordPivot.localRotation = smoothedRot;
            }
        }
    }
}