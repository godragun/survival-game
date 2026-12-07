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

        private void Update()
        {
            if (Mathf.Abs(degreesPerSecond) > 0.01f)
            {
                transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World);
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
