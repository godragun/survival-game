using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Runtime diegetic atmosphere shifts: quarantine fog/tint, power-restored warmth,
    /// and final transmission bloom — all offline, no external APIs.
    /// </summary>
    public class AtmosphereDirector : MonoBehaviour
    {
        [SerializeField] private float quarantineFogDensity = 0.0115f;
        [SerializeField] private Color quarantineFogColor = new Color(0.42f, 0.52f, 0.48f);
        [SerializeField] private Color defaultFogColor = new Color(0.60f, 0.77f, 0.86f);
        [SerializeField] private float defaultFogDensity = 0.0058f;
        [SerializeField] private float poweredFogDensity = 0.0046f;
        [SerializeField] private Color poweredFogColor = new Color(0.58f, 0.74f, 0.82f);
        [SerializeField] private float transmitFogDensity = 0.0038f;
        [SerializeField] private Color transmitFogColor = new Color(0.45f, 0.78f, 0.72f);

        private PowerCableNetwork powerNetwork;
        private MilitaryRadioStation radio;
        private DayNightCycle cachedDayNight;
        private FirstPersonPlayerController cachedPlayer;
        private ZombieZoneSpawner[] cachedZones;
        private Volume globalVolume;
        private ColorAdjustments colorAdj;
        private Bloom bloom;
        private float quarantineBlend;
        private float powerBlend;
        private float transmitBlend;
        private bool cachedInQuarantine;
        private float nextZoneCheckTime;
        private bool hooked;

        public static AtmosphereDirector EnsureInScene()
        {
            AtmosphereDirector existing = FindAnyObjectByType<AtmosphereDirector>();
            if (existing != null) return existing;
            GameObject go = new GameObject("AtmosphereDirector");
            return go.AddComponent<AtmosphereDirector>();
        }

        private void Awake()
        {
            defaultFogColor = RenderSettings.fogColor;
            if (RenderSettings.fogDensity > 0.0001f)
            {
                defaultFogDensity = RenderSettings.fogDensity;
            }

            CacheRefs();
        }

        private void OnEnable()
        {
            Hook();
        }

        private void OnDisable()
        {
            Unhook();
        }

        private void CacheRefs()
        {
            if (powerNetwork == null) powerNetwork = FindAnyObjectByType<PowerCableNetwork>();
            if (radio == null) radio = FindAnyObjectByType<MilitaryRadioStation>();
            if (cachedDayNight == null) cachedDayNight = FindAnyObjectByType<DayNightCycle>();
            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonPlayerController>();
            if (cachedZones == null || cachedZones.Length == 0) cachedZones = FindObjectsByType<ZombieZoneSpawner>();
            if (globalVolume == null)
            {
                Volume[] volumes = FindObjectsByType<Volume>();
                for (int i = 0; i < volumes.Length; i++)
                {
                    if (volumes[i] != null && volumes[i].isGlobal)
                    {
                        globalVolume = volumes[i];
                        break;
                    }
                }
            }

            if (globalVolume != null && globalVolume.profile != null)
            {
                globalVolume.profile.TryGet(out colorAdj);
                globalVolume.profile.TryGet(out bloom);
            }
        }

        private void Hook()
        {
            if (hooked) return;
            CacheRefs();
            if (powerNetwork != null)
            {
                powerNetwork.OnPowerRestored += HandlePowerRestored;
            }

            if (radio != null)
            {
                radio.OnTransmissionCompleted += HandleTransmissionCompleted;
            }

            hooked = true;
        }

        private void Unhook()
        {
            if (!hooked) return;
            if (powerNetwork != null)
            {
                powerNetwork.OnPowerRestored -= HandlePowerRestored;
            }

            if (radio != null)
            {
                radio.OnTransmissionCompleted -= HandleTransmissionCompleted;
            }

            hooked = false;
        }

        private void HandlePowerRestored()
        {
            powerBlend = 1f;
            ProceduralSfx.PlayAtPoint("cable_connect", transform.position, 0.35f);
        }

        private void HandleTransmissionCompleted()
        {
            transmitBlend = 1f;
        }

        private void Update()
        {
            if (!hooked) Hook();

            float quarantineTarget = PlayerInQuarantine() ? 1f : 0f;
            quarantineBlend = Mathf.MoveTowards(quarantineBlend, quarantineTarget, Time.deltaTime * 0.85f);

            if (powerNetwork != null && powerNetwork.HasPower)
            {
                powerBlend = Mathf.MoveTowards(powerBlend, 1f, Time.deltaTime * 0.4f);
            }

            if (GameStateManager.Instance != null &&
                GameStateManager.Instance.CurrentState == GameState.SignalTransmitting)
            {
                transmitBlend = Mathf.MoveTowards(transmitBlend, 1f, Time.deltaTime * 0.55f);
            }

            ApplyAtmosphere();
        }

        private bool PlayerInQuarantine()
        {
            if (Time.unscaledTime < nextZoneCheckTime) return cachedInQuarantine;
            nextZoneCheckTime = Time.unscaledTime + 0.25f;

            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonPlayerController>();
            if (cachedPlayer == null) { cachedInQuarantine = false; return false; }

            if (cachedZones == null || cachedZones.Length == 0)
            {
                cachedZones = FindObjectsByType<ZombieZoneSpawner>();
            }

            Vector3 pp = cachedPlayer.transform.position;
            cachedInQuarantine = false;
            for (int i = 0; i < cachedZones.Length; i++)
            {
                ZombieZoneSpawner z = cachedZones[i];
                if (z == null) continue;
                float dx = pp.x - z.transform.position.x;
                float dz = pp.z - z.transform.position.z;
                if ((dx * dx + dz * dz) <= 100f)
                {
                    cachedInQuarantine = true;
                    break;
                }
            }

            return cachedInQuarantine;
        }

        private void ApplyAtmosphere()
        {
            // Respect DayNightCycle base fog when present — only layer story state on top
            Color fog = cachedDayNight != null ? RenderSettings.fogColor : defaultFogColor;
            float density = cachedDayNight != null ? Mathf.Max(RenderSettings.fogDensity, defaultFogDensity * 0.85f) : defaultFogDensity;

            fog = Color.Lerp(fog, quarantineFogColor, quarantineBlend * 0.75f);
            density = Mathf.Lerp(density, quarantineFogDensity, quarantineBlend * 0.7f);

            fog = Color.Lerp(fog, poweredFogColor, powerBlend * 0.45f);
            density = Mathf.Lerp(density, poweredFogDensity, powerBlend * 0.35f);

            fog = Color.Lerp(fog, transmitFogColor, transmitBlend * 0.65f);
            density = Mathf.Lerp(density, transmitFogDensity, transmitBlend * 0.5f);

            RenderSettings.fog = true;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = density;

            if (colorAdj != null)
            {
                float sat = Mathf.Lerp(8f, -12f, quarantineBlend);
                sat = Mathf.Lerp(sat, 18f, powerBlend * 0.6f);
                sat = Mathf.Lerp(sat, 28f, transmitBlend);
                colorAdj.saturation.Override(sat);

                Color filter = Color.Lerp(Color.white, new Color(0.78f, 0.92f, 0.82f), quarantineBlend);
                filter = Color.Lerp(filter, new Color(1f, 0.96f, 0.88f), powerBlend * 0.5f);
                filter = Color.Lerp(filter, new Color(0.78f, 1f, 0.92f), transmitBlend);
                colorAdj.colorFilter.Override(filter);
            }

            if (bloom != null)
            {
                float bloomVal = Mathf.Lerp(0.55f, 0.85f, quarantineBlend * 0.35f);
                bloomVal = Mathf.Lerp(bloomVal, 1.15f, powerBlend * 0.5f);
                bloomVal = Mathf.Lerp(bloomVal, 1.65f, transmitBlend);
                bloom.intensity.Override(bloomVal);
            }
        }
    }
}
