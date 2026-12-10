using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Trigger volume for deep water / drowning hazard.
    /// Staying submerged drains Oxygen from 100% -> 0% over drownSeconds; escaping to dry land recovers Oxygen.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class HazardZone : MonoBehaviour
    {
        [Header("Drowning")]
        [SerializeField] private float drownSeconds = 6.5f;
        [SerializeField] private float recoverRatePerSecond = 0.38f;
        [SerializeField] private string playerTag = "Player";
        [SerializeField] private string warningMessage = "Deep water! Swim back to shore or you will drown!";

        [Header("Respawn (unused in drowning mode, kept for compatibility)")]
        [SerializeField] private Transform respawnPoint;

        private static float oxygen01 = 1f;
        private static int submergedZoneCount;
        private static int lastUpdatedFrame = -1;
        private static bool warningShownForDip;

        private bool playerInside;
        private Transform playerTransform;

        public static float CurrentOxygen01 => oxygen01;
        public static bool IsSubmerged => submergedZoneCount > 0;

        // Legacy properties kept for HUD/compatibility
        public static int RemainingHits => Mathf.CeilToInt(oxygen01 * 100f);
        public static int MaxHits => 100;

        private void Awake()
        {
            oxygen01 = 1f;
            submergedZoneCount = 0;
            lastUpdatedFrame = -1;
            warningShownForDip = false;
        }

        private void Reset()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void Update()
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsGameplayInputAllowed)
            {
                return;
            }

            if (playerInside && playerTransform != null && IsSafelyOutOfDeepWater(playerTransform))
            {
                // Player climbed onto shore, dock, or boat
                SetSubmerged(false);
            }

            // Ensure oxygen ticks only once per frame even with multiple HazardZone triggers
            if (lastUpdatedFrame == Time.frameCount)
            {
                return;
            }

            lastUpdatedFrame = Time.frameCount;

            if (submergedZoneCount > 0)
            {
                if (!warningShownForDip)
                {
                    warningShownForDip = true;
                    ProceduralSfx.PlayAtPoint("hazard", playerTransform != null ? playerTransform.position : transform.position, 0.55f);
                    FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(warningMessage, 2.8f);
                }

                oxygen01 = Mathf.Max(0f, oxygen01 - (Time.deltaTime / Mathf.Max(1f, drownSeconds)));
                if (oxygen01 <= 0f)
                {
                    PlayerHealth health = playerTransform != null
                        ? (playerTransform.GetComponent<PlayerHealth>() ?? playerTransform.GetComponentInParent<PlayerHealth>())
                        : null;

                    if (health != null)
                    {
                        health.TakeDamage(38f * Time.deltaTime, playerTransform.position, "Drowned in deep water!", bypassInvulnerability: true);
                    }
                    else
                    {
                        submergedZoneCount = 0;
                        FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Drowned in deep water!", 2.5f);
                        GameStateManager.Instance?.TriggerGameOver();
                    }
                }
            }
            else if (oxygen01 < 1f)
            {
                warningShownForDip = false;
                oxygen01 = Mathf.Min(1f, oxygen01 + recoverRatePerSecond * Time.deltaTime);
            }
            else
            {
                warningShownForDip = false;
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (!IsPlayer(other))
            {
                return;
            }

            playerTransform = other.GetComponentInParent<FirstPersonPlayerController>()?.transform ?? other.transform;
            bool under = !IsSafelyOutOfDeepWater(playerTransform);
            SetSubmerged(under);
        }

        private static bool IsSafelyOutOfDeepWater(Transform pt)
        {
            if (pt == null) return true;
            if (DungeonLevelManager.Instance != null && DungeonLevelManager.Instance.IsPlayerInsideDungeon) return true;
            FirstPersonPlayerController pc = pt.GetComponent<FirstPersonPlayerController>();
            if (pc != null && pc.IsInBoat) return true;

            if (pt.position.y > 0.35f) return true;
            if (pt.position.y > -0.15f)
            {
                Terrain t = Terrain.activeTerrain;
                if (t != null && (t.SampleHeight(pt.position) + t.transform.position.y) >= -0.45f)
                {
                    return true;
                }
                if (Physics.Raycast(pt.position + Vector3.up * 0.25f, Vector3.down, out RaycastHit hit, 1.35f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!(hit.collider is TerrainCollider) && hit.collider.GetComponentInParent<FirstPersonPlayerController>() == null)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsPlayer(other))
            {
                return;
            }

            SetSubmerged(false);
        }

        private void OnDisable()
        {
            SetSubmerged(false);
        }

        private void SetSubmerged(bool value)
        {
            if (playerInside == value)
            {
                return;
            }

            playerInside = value;
            submergedZoneCount = Mathf.Max(0, submergedZoneCount + (value ? 1 : -1));
        }

        private bool IsPlayer(Collider other)
        {
            if (other == null) return false;
            if (!string.IsNullOrEmpty(playerTag) && other.CompareTag(playerTag)) return true;
            return other.GetComponentInParent<FirstPersonPlayerController>() != null;
        }

        public void SetRespawnPoint(Transform point)
        {
            respawnPoint = point;
        }
    }
}
