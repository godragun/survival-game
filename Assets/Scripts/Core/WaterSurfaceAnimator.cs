using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Animates ocean UV ripples and gentle tidal heave offline without custom shaders.
    /// </summary>
    public class WaterSurfaceAnimator : MonoBehaviour
    {
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Vector2 baseScrollSpeed = new Vector2(0.018f, 0.011f);
        [SerializeField] private Vector2 normalScrollSpeed = new Vector2(-0.014f, 0.021f);
        [SerializeField] private float waveBobAmplitude = 0.045f;
        [SerializeField] private float waveBobSpeed = 1.15f;

        private Vector3 basePosition;
        private MaterialPropertyBlock propertyBlock;
        private Vector2 baseTiling = new Vector2(160f, 160f);

        private void Awake()
        {
            basePosition = transform.position;
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<Renderer>();
            }

            if (targetRenderer != null && targetRenderer.sharedMaterial != null && targetRenderer.sharedMaterial.HasProperty("_BaseMap"))
            {
                baseTiling = targetRenderer.sharedMaterial.GetTextureScale("_BaseMap");
                if (baseTiling.sqrMagnitude < 0.01f)
                {
                    baseTiling = new Vector2(160f, 160f);
                }
            }

            propertyBlock = new MaterialPropertyBlock();
        }

        private void Update()
        {
            float t = Time.time;
            float bob = Mathf.Sin(t * waveBobSpeed) * waveBobAmplitude;
            transform.position = new Vector3(basePosition.x, basePosition.y + bob, basePosition.z);

            if (targetRenderer == null)
            {
                return;
            }

            Vector2 offA = new Vector2(Mathf.Repeat(t * baseScrollSpeed.x, 1f), Mathf.Repeat(t * baseScrollSpeed.y, 1f));
            Vector2 offB = new Vector2(Mathf.Repeat(t * normalScrollSpeed.x, 1f), Mathf.Repeat(t * normalScrollSpeed.y, 1f));

            targetRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetVector("_BaseMap_ST", new Vector4(baseTiling.x, baseTiling.y, offA.x, offA.y));
            propertyBlock.SetVector("_BumpMap_ST", new Vector4(baseTiling.x * 1.15f, baseTiling.y * 1.15f, offB.x, offB.y));
            targetRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
