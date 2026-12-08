using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Offline voiced dialogue & male effort sound bank populated from downloaded Asset Store
    /// packs (Effort Sounds Male & NPC Merchants Voice Pack), with ProceduralSfx fallback.
    /// </summary>
    public class VoiceAndEffortAudio : MonoBehaviour
    {
        public static VoiceAndEffortAudio Instance { get; private set; }

        [Header("Player / NPC Effort Grunts")]
        [SerializeField] private AudioClip[] effortGrunts;

        [Header("NPC Merchant / Survivor Voice Lines")]
        [SerializeField] private AudioClip[] npcGreetings;
        [SerializeField] private AudioClip[] npcTradeSuccess;
        [SerializeField] private AudioClip[] npcCantAfford;
        [SerializeField] private AudioClip[] npcFarewell;

        private float lastEffortTime = -10f;
        private float lastVoiceTime = -10f;

        public static VoiceAndEffortAudio EnsureInScene()
        {
            if (Instance != null) return Instance;
            VoiceAndEffortAudio existing = FindAnyObjectByType<VoiceAndEffortAudio>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("VoiceAndEffortAudio");
            return go.AddComponent<VoiceAndEffortAudio>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ConfigureClips(
            AudioClip[] efforts,
            AudioClip[] greetings,
            AudioClip[] tradeOk,
            AudioClip[] cantAfford,
            AudioClip[] farewells)
        {
            effortGrunts = efforts;
            npcGreetings = greetings;
            npcTradeSuccess = tradeOk;
            npcCantAfford = cantAfford;
            npcFarewell = farewells;
        }

        public static void PlayEffortGrunt(Vector3 pos, float volume = 0.62f, float pitchMin = 0.90f, float pitchMax = 1.08f)
        {
            if (Instance == null || Instance.effortGrunts == null || Instance.effortGrunts.Length == 0)
            {
                ProceduralSfx.PlayAtPoint("sword_swing", pos, volume * 0.55f);
                return;
            }

            if (Time.unscaledTime - Instance.lastEffortTime < 0.22f) return;
            Instance.lastEffortTime = Time.unscaledTime;

            AudioClip clip = Instance.effortGrunts[Random.Range(0, Instance.effortGrunts.Length)];
            if (clip != null)
            {
                PlayClip(clip, pos, volume, Random.Range(pitchMin, pitchMax));
            }
        }

        public static void PlayNpcGreeting(Vector3 pos) => PlayVoiceArray(Instance?.npcGreetings, "pickup", pos, 0.78f);
        public static void PlayNpcTradeSuccess(Vector3 pos) => PlayVoiceArray(Instance?.npcTradeSuccess, "coin", pos, 0.80f);
        public static void PlayNpcCantAfford(Vector3 pos) => PlayVoiceArray(Instance?.npcCantAfford, "minigame_fail", pos, 0.78f);
        public static void PlayNpcFarewell(Vector3 pos) => PlayVoiceArray(Instance?.npcFarewell, "minigame_tick", pos, 0.72f);

        private static void PlayVoiceArray(AudioClip[] arr, string fallbackId, Vector3 pos, float volume)
        {
            if (Instance == null || arr == null || arr.Length == 0)
            {
                ProceduralSfx.PlayAtPoint(fallbackId, pos, volume * 0.7f);
                return;
            }

            if (Time.unscaledTime - Instance.lastVoiceTime < 0.35f) return;
            Instance.lastVoiceTime = Time.unscaledTime;

            AudioClip clip = arr[Random.Range(0, arr.Length)];
            if (clip != null)
            {
                PlayClip(clip, pos, volume, Random.Range(0.96f, 1.04f));
            }
        }

        private static void PlayClip(AudioClip clip, Vector3 pos, float volume, float pitch)
        {
            GameObject go = new GameObject("TempVoiceSfx");
            go.transform.position = pos;
            AudioSource src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume);
            src.pitch = pitch;
            src.spatialBlend = pos == Vector3.zero ? 0f : 0.45f;
            src.minDistance = 4f;
            src.maxDistance = 30f;
            src.Play();
            Object.Destroy(go, (clip.length / Mathf.Max(0.5f, pitch)) + 0.1f);
        }
    }
}
