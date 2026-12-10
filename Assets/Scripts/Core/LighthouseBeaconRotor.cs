using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Smoothly rotates the Lighthouse beacon beam or flickers camp firelight offline.
    /// </summary>
    public class LighthouseBeaconRotor : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 26f;
        [SerializeField] private Light flickerLight;
        [SerializeField] private float baseIntensity = 2.8f;
        [SerializeField] private float flickerAmount = 0.45f;

        private bool surgeActive;

        public void SetSignalSurge(bool active)
        {
            surgeActive = active;
            Light[] ls = GetComponentsInChildren<Light>(true);
            for (int i = 0; i < ls.Length; i++)
            {
                if (ls[i] == null) continue;
                ls[i].color = active ? new Color(0.45f, 1f, 0.88f) : new Color(1f, 0.90f, 0.62f);
                ls[i].intensity = active ? Mathf.Max(ls[i].intensity, 28f) * 1.65f : ls[i].intensity;
            }
        }

        private void Update()
        {
            if (Mathf.Abs(degreesPerSecond) > 0.01f)
            {
                float spd = surgeActive ? degreesPerSecond * 2.2f : degreesPerSecond;
                transform.Rotate(0f, spd * Time.deltaTime, 0f, Space.World);
            }

            if (flickerLight != null)
            {
                float wave = Mathf.PerlinNoise(Time.time * 5.2f, 1.7f) - 0.5f;
                flickerLight.intensity = Mathf.Max(0.5f, baseIntensity + wave * 2f * flickerAmount);
            }
        }

        public void ConfigureFlicker(Light target, float intensity, float amount)
        {
            degreesPerSecond = 0f;
            flickerLight = target;
            baseIntensity = intensity;
            flickerAmount = amount;
        }
    }
}
