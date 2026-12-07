using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Offline day → afternoon → dusk → night lighting cycle for LAST SIGNAL.
    /// Drives sun rotation, ambient/fog colors, and subtle post volume shifts.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        [Header("Timing")]
        [SerializeField] private float fullDaySeconds = 420f; // ~7 min full loop for demos
        [SerializeField, Range(0f, 1f)] private float startNormalizedTime = 0.22f; // morning

        [Header("Sun")]
        [SerializeField] private Light sunLight;
        [SerializeField] private float sunIntensityDay = 1.35f;
        [SerializeField] private float sunIntensityNight = 0.08f;
        [SerializeField] private float moonFillIntensity = 0.22f;

        [Header("Colors")]
        [SerializeField] private Gradient sunColor;
        [SerializeField] private Gradient fogColor;
        [SerializeField] private Gradient ambientSky;
        [SerializeField] private Gradient ambientEquator;

        private Light fillLight;
        private Volume globalVolume;
        private ColorAdjustments colorAdj;
        private WhiteBalance whiteBalance;
        private float time01;
        private float baseFogDensity = 0.0058f;

        public float NormalizedTime => time01;
        public string PhaseLabel
        {
            get
            {
                if (time01 < 0.20f) return "Dawn";
                if (time01 < 0.40f) return "Morning";
                if (time01 < 0.55f) return "Afternoon";
                if (time01 < 0.70f) return "Golden Hour";
                if (time01 < 0.85f) return "Dusk";
                return "Night";
            }
        }

        public static DayNightCycle EnsureInScene(Light sun = null)
        {
            DayNightCycle existing = FindAnyObjectByType<DayNightCycle>();
            if (existing != null)
            {
                if (sun != null) existing.sunLight = sun;
                return existing;
            }

            GameObject go = new GameObject("DayNightCycle");
            DayNightCycle cycle = go.AddComponent<DayNightCycle>();
            cycle.sunLight = sun;
            return cycle;
        }

        private void Awake()
        {
            EnsureGradients();
            time01 = startNormalizedTime;
            if (sunLight == null)
            {
                Light[] lights = FindObjectsByType<Light>();
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i] != null && lights[i].type == LightType.Directional)
                    {
                        sunLight = lights[i];
                        break;
                    }
                }
            }

            if (fillLight == null && sunLight != null)
            {
                Transform existing = sunLight.transform.Find("MoonFill");
                if (existing != null)
                {
                    fillLight = existing.GetComponent<Light>();
                }
                else
                {
                    GameObject fillGo = new GameObject("MoonFill");
                    fillGo.transform.SetParent(sunLight.transform.parent != null ? sunLight.transform.parent : transform, false);
                    fillLight = fillGo.AddComponent<Light>();
                    fillLight.type = LightType.Directional;
                    fillLight.shadows = LightShadows.None;
                }
            }

            Volume[] volumes = FindObjectsByType<Volume>();
            for (int i = 0; i < volumes.Length; i++)
            {
                if (volumes[i] != null && volumes[i].isGlobal)
                {
                    globalVolume = volumes[i];
                    break;
                }
            }

            if (globalVolume != null && globalVolume.profile != null)
            {
                globalVolume.profile.TryGet(out colorAdj);
                globalVolume.profile.TryGet(out whiteBalance);
            }

            if (RenderSettings.fogDensity > 0.0001f)
            {
                baseFogDensity = RenderSettings.fogDensity;
            }

            Apply();
        }

        private void EnsureGradients()
        {
            if (sunColor == null || sunColor.colorKeys == null || sunColor.colorKeys.Length == 0)
            {
                sunColor = new Gradient();
                sunColor.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(1.0f, 0.55f, 0.35f), 0.0f),
                        new GradientColorKey(new Color(1.0f, 0.94f, 0.82f), 0.25f),
                        new GradientColorKey(new Color(1.0f, 0.97f, 0.90f), 0.45f),
                        new GradientColorKey(new Color(1.0f, 0.62f, 0.32f), 0.68f),
                        new GradientColorKey(new Color(0.35f, 0.45f, 0.85f), 0.88f),
                        new GradientColorKey(new Color(0.55f, 0.62f, 1.0f), 1.0f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(1f, 0f),
                        new GradientAlphaKey(1f, 1f)
                    });
            }

            if (fogColor == null || fogColor.colorKeys == null || fogColor.colorKeys.Length == 0)
            {
                fogColor = new Gradient();
                fogColor.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(0.72f, 0.78f, 0.88f), 0.0f),
                        new GradientColorKey(new Color(0.60f, 0.77f, 0.86f), 0.30f),
                        new GradientColorKey(new Color(0.70f, 0.74f, 0.78f), 0.55f),
                        new GradientColorKey(new Color(0.78f, 0.52f, 0.38f), 0.70f),
                        new GradientColorKey(new Color(0.18f, 0.22f, 0.38f), 0.90f),
                        new GradientColorKey(new Color(0.10f, 0.12f, 0.22f), 1.0f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(1f, 0f),
                        new GradientAlphaKey(1f, 1f)
                    });
            }

            if (ambientSky == null || ambientSky.colorKeys == null || ambientSky.colorKeys.Length == 0)
            {
                ambientSky = new Gradient();
                ambientSky.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(0.55f, 0.65f, 0.90f), 0.0f),
                        new GradientColorKey(new Color(0.45f, 0.70f, 0.95f), 0.35f),
                        new GradientColorKey(new Color(0.70f, 0.55f, 0.40f), 0.68f),
                        new GradientColorKey(new Color(0.08f, 0.10f, 0.22f), 0.92f),
                        new GradientColorKey(new Color(0.05f, 0.07f, 0.16f), 1.0f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(1f, 0f),
                        new GradientAlphaKey(1f, 1f)
                    });
            }

            if (ambientEquator == null || ambientEquator.colorKeys == null || ambientEquator.colorKeys.Length == 0)
            {
                ambientEquator = new Gradient();
                ambientEquator.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(0.70f, 0.68f, 0.58f), 0.0f),
                        new GradientColorKey(new Color(0.65f, 0.72f, 0.55f), 0.40f),
                        new GradientColorKey(new Color(0.75f, 0.48f, 0.32f), 0.70f),
                        new GradientColorKey(new Color(0.12f, 0.14f, 0.22f), 1.0f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(1f, 0f),
                        new GradientAlphaKey(1f, 1f)
                    });
            }
        }

        private void Update()
        {
            if (GameStateManager.Instance != null &&
                (GameStateManager.Instance.IsPaused || GameStateManager.Instance.CurrentState == GameState.MiniGame))
            {
                return;
            }

            float duration = Mathf.Max(60f, fullDaySeconds);
            time01 = Mathf.Repeat(time01 + Time.deltaTime / duration, 1f);
            Apply();
        }

        private void Apply()
        {
            // Map 0..1 to sun arc: dawn near horizon → noon overhead → night below
            float sunPitch = Mathf.Lerp(-8f, 188f, time01);
            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Euler(sunPitch, 35f, 0f);
                sunLight.color = sunColor.Evaluate(time01);

                float dayness = Mathf.Clamp01(Mathf.Sin(time01 * Mathf.PI));
                sunLight.intensity = Mathf.Lerp(sunIntensityNight, sunIntensityDay, dayness);
                sunLight.shadowStrength = Mathf.Lerp(0.25f, 0.85f, dayness);
            }

            if (fillLight != null)
            {
                fillLight.transform.rotation = Quaternion.Euler(Mathf.Lerp(165f, -10f, time01), -140f, 0f);
                float nightness = 1f - Mathf.Clamp01(Mathf.Sin(time01 * Mathf.PI));
                fillLight.color = new Color(0.55f, 0.68f, 1f);
                fillLight.intensity = moonFillIntensity * nightness;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky.Evaluate(time01);
            RenderSettings.ambientEquatorColor = ambientEquator.Evaluate(time01);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.22f, 0.20f, 0.16f), new Color(0.04f, 0.05f, 0.08f), 1f - Mathf.Sin(time01 * Mathf.PI));

            RenderSettings.fog = true;
            RenderSettings.fogColor = fogColor.Evaluate(time01);
            float nightFog = Mathf.Lerp(1f, 1.55f, Mathf.Clamp01((time01 - 0.75f) / 0.25f));
            RenderSettings.fogDensity = baseFogDensity * nightFog;

            if (colorAdj != null)
            {
                float exposure = Mathf.Lerp(-0.35f, 0.15f, Mathf.Sin(time01 * Mathf.PI));
                colorAdj.postExposure.Override(exposure);
                float tempSat = Mathf.Lerp(6f, 18f, Mathf.Sin(time01 * Mathf.PI));
                if (time01 > 0.75f) tempSat = Mathf.Lerp(tempSat, -8f, (time01 - 0.75f) / 0.25f);
                colorAdj.saturation.Override(tempSat);
            }

            if (whiteBalance != null)
            {
                float temp = Mathf.Lerp(8f, -12f, Mathf.Abs(time01 - 0.5f) * 2f);
                if (time01 > 0.65f && time01 < 0.8f) temp = 28f; // golden hour warmth
                if (time01 >= 0.85f) temp = -18f;
                whiteBalance.temperature.Override(temp);
            }
        }
    }
}
