using UnityEngine;

namespace Gamora.LastSignal
{
    public enum DragonState
    {
        Sleeping = 0,
        Suspicious = 1,
        Awake = 2,
        Defeated = 3
    }

    /// <summary>
    /// Stealth noise & proximity awareness system for the Floor 4 Sleeping Dragon.
    /// Allows stealth playthroughs behind pillars (walking slowly) or wakes the Dragon if sprinting, jumping, firing gunshots, or getting too close.
    /// </summary>
    public class DragonAwarenessSystem : MonoBehaviour
    {
        [SerializeField] private float hearingRadius = 28f;
        [SerializeField] private float closeWakeDistance = 6.2f;

        private DragonState state = DragonState.Sleeping;
        private float awareness01;
        private Vector3 lastHeardNoisePos;
        private float decayDelayTimer;
        private FirstPersonPlayerController cachedPlayer;
        private float nextPlayerSearchTime;

        public DragonState State => state;
        public float Awareness01 => awareness01;
        public Vector3 LastHeardNoisePos => lastHeardNoisePos;

        public void SetDefeated(bool updateCampaignFlag = true)
        {
            state = DragonState.Defeated;
            awareness01 = 0f;
            if (updateCampaignFlag && CampaignStoryManager.Instance != null) CampaignStoryManager.Instance.DragonDefeated = true;
        }

        public void ForceAwake(Vector3 sourcePos)
        {
            if (state == DragonState.Defeated) return;
            lastHeardNoisePos = sourcePos;
            awareness01 = 1f;
            state = DragonState.Awake;
            if (CampaignStoryManager.Instance != null) CampaignStoryManager.Instance.DragonAwakened = true;
        }

        public void ReportNoise(Vector3 origin, float noiseStrength01)
        {
            if (state == DragonState.Awake || state == DragonState.Defeated) return;

            float dist = Vector3.Distance(transform.position, origin);
            if (dist > hearingRadius) return;

            float falloff = 1f - Mathf.Clamp01(dist / hearingRadius);
            float add = noiseStrength01 * Mathf.Lerp(0.35f, 1.35f, falloff);
            AddAwareness(add, origin);
        }

        public void AddAwareness(float delta, Vector3 sourcePos)
        {
            if (state == DragonState.Awake || state == DragonState.Defeated || delta <= 0f) return;
            awareness01 = Mathf.Clamp01(awareness01 + delta);
            lastHeardNoisePos = sourcePos;
            decayDelayTimer = 1.6f;

            if (awareness01 >= 1f)
            {
                state = DragonState.Awake;
                if (CampaignStoryManager.Instance != null) CampaignStoryManager.Instance.DragonAwakened = true;
            }
            else if (awareness01 >= 0.35f)
            {
                state = DragonState.Suspicious;
            }
        }

        private void Update()
        {
            if (state == DragonState.Defeated) return;

            if (cachedPlayer == null && Time.unscaledTime >= nextPlayerSearchTime)
            {
                nextPlayerSearchTime = Time.unscaledTime + 1.0f;
                cachedPlayer = FindAnyObjectByType<FirstPersonPlayerController>();
            }
            if (cachedPlayer != null && state != DragonState.Awake)
            {
                float d = Vector3.Distance(transform.position, cachedPlayer.transform.position);
                if (d < closeWakeDistance)
                {
                    AddAwareness(0.38f * Time.deltaTime, cachedPlayer.transform.position);
                }
            }

            if (state != DragonState.Awake)
            {
                if (decayDelayTimer > 0f)
                {
                    decayDelayTimer -= Time.deltaTime;
                }
                else if (awareness01 > 0f)
                {
                    awareness01 = Mathf.Max(0f, awareness01 - 0.09f * Time.deltaTime);
                    if (awareness01 < 0.26f)
                    {
                        state = DragonState.Sleeping;
                    }
                }
            }
        }

        public string GetHudStatusString() => state switch
        {
            DragonState.Defeated => "DRAGON: SLAIN",
            DragonState.Awake => "DRAGON: AWAKE! (DANGER)",
            DragonState.Suspicious => $"DRAGON: SUSPICIOUS ({Mathf.RoundToInt(awareness01 * 100f)}%)",
            _ => $"DRAGON: SLEEPING ({Mathf.RoundToInt(awareness01 * 100f)}%)"
        };
    }
}
