using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// One Power Cable junction/node. Player connects nodes in sequence from the Generator to the Radio.
    /// </summary>
    public class PowerCableNode : MonoBehaviour, IInteractable
    {
        [Header("Identity")]
        [SerializeField] private int nodeIndex;
        [SerializeField] private PowerCableNetwork network;

        [Header("Visual")]
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Renderer[] linkedCableRenderers;
        [SerializeField] private Light statusLight;
        [SerializeField] private Color disconnectedColor = new Color(0.35f, 0.32f, 0.30f);
        [SerializeField] private Color readyColor = new Color(0.95f, 0.65f, 0.15f);
        [SerializeField] private Color connectedColor = new Color(0.18f, 0.95f, 0.42f);
        [SerializeField] private GameObject connectedEffect;

        private bool connected;
        private MaterialPropertyBlock propertyBlock;
        private float energyPhase;
        private float wrongFlash;
        private float idleSparkTimer;

        public int NodeIndex => nodeIndex;
        public bool IsConnected => connected;

        public string InteractionPrompt
        {
            get
            {
                if (connected)
                {
                    return $"Cable Node #{nodeIndex + 1} Powered";
                }

                if (network == null || !network.IsSourcePowered)
                {
                    return "Cable Offline — Start Generator with Fuse First";
                }

                if (network.CanConnect(this))
                {
                    return $"Connect Power Cable ({nodeIndex + 1}/{network.TotalNodes}) [E]";
                }

                return $"Connect Cable Node #{network.NextExpectedIndex + 1} First";
            }
        }

        private void Awake()
        {
            EnsurePropertyBlock();
            ApplyVisual();
        }

        private void Update()
        {
            if (wrongFlash > 0f)
            {
                wrongFlash -= Time.deltaTime;
            }

            energyPhase += Time.deltaTime * (connected ? 4.5f : 1.8f);
            if (connected)
            {
                idleSparkTimer -= Time.deltaTime;
                if (idleSparkTimer <= 0f)
                {
                    idleSparkTimer = Random.Range(2.4f, 4.2f);
                    ProceduralVfxFactory.SpawnBurst(
                        "VFX_NodeSpark",
                        transform.position + Vector3.up * 0.65f,
                        new Color(0.25f, 1f, 0.72f, 0.92f),
                        new Color(0.18f, 0.88f, 1f, 0.8f),
                        count: 7, minSpeed: 0.9f, maxSpeed: 2.3f,
                        minSize: 0.03f, maxSize: 0.075f, lifetime: 0.34f, gravity: 0.4f, radius: 0.14f, additive: true);
                }
            }

            if (connected || (network != null && network.IsSourcePowered && network.CanConnect(this)))
            {
                ApplyVisual();
            }
            else if (wrongFlash > 0f)
            {
                ApplyVisual();
            }
        }

        public void Configure(PowerCableNetwork owner, int index)
        {
            network = owner;
            nodeIndex = index;
        }

        public void BindVisuals(Renderer nodeRenderer, Renderer[] segmentRenderers, Light lightRef)
        {
            targetRenderer = nodeRenderer;
            linkedCableRenderers = segmentRenderers;
            statusLight = lightRef;
            ApplyVisual();
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return !connected && interactor != null;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (connected || network == null)
            {
                return;
            }

            if (network.IsSourcePowered && !network.CanConnect(this))
            {
                wrongFlash = 0.55f;
                ProceduralSfx.PlayAtPoint("minigame_tick", transform.position, 0.45f);
            }

            network.TryConnect(this);
        }

        public void SetConnected(bool value)
        {
            connected = value;
            ApplyVisual();
        }

        public void RefreshVisual()
        {
            ApplyVisual();
        }

        private void EnsurePropertyBlock()
        {
            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }
        }

        private void ApplyVisual()
        {
            EnsurePropertyBlock();

            if (connectedEffect != null)
            {
                connectedEffect.SetActive(connected);
            }

            bool sourceReady = network != null && network.IsSourcePowered;
            bool isNext = sourceReady && network != null && network.CanConnect(this);
            Color nodeColor = connected ? connectedColor : (sourceReady ? readyColor : disconnectedColor);
            if (wrongFlash > 0f && !connected)
            {
                nodeColor = Color.Lerp(nodeColor, new Color(1f, 0.15f, 0.1f), Mathf.PingPong(wrongFlash * 10f, 1f));
            }

            float chase = 0.55f + 0.45f * Mathf.Sin(energyPhase + nodeIndex * 0.85f);
            Color emission = connected
                ? connectedColor * (1.4f + chase * 0.9f)
                : (isNext ? readyColor * (0.55f + chase * 0.7f) : Color.black);

            if (statusLight != null)
            {
                statusLight.color = nodeColor;
                statusLight.intensity = connected
                    ? 2.0f + chase * 1.1f
                    : (isNext ? 1.0f + chase * 0.8f : (sourceReady ? 0.55f : 0.25f));
            }

            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<Renderer>();
            }

            if (targetRenderer != null)
            {
                targetRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_BaseColor", nodeColor);
                propertyBlock.SetColor("_Color", nodeColor);
                propertyBlock.SetColor("_EmissionColor", emission);
                targetRenderer.SetPropertyBlock(propertyBlock);
            }

            if (linkedCableRenderers != null)
            {
                for (int i = 0; i < linkedCableRenderers.Length; i++)
                {
                    Renderer r = linkedCableRenderers[i];
                    if (r == null) continue;

                    float segChase = 0.5f + 0.5f * Mathf.Sin(energyPhase * 1.4f - i * 0.9f + nodeIndex);
                    Color cableColor = connected
                        ? Color.Lerp(new Color(0.12f, 0.45f, 0.28f), connectedColor, 0.55f + segChase * 0.45f)
                        : new Color(0.20f, 0.20f, 0.22f);
                    Color cableEmission = connected
                        ? connectedColor * (0.9f + segChase * 1.2f)
                        : Color.black;

                    r.GetPropertyBlock(propertyBlock);
                    propertyBlock.SetColor("_BaseColor", cableColor);
                    propertyBlock.SetColor("_Color", cableColor);
                    propertyBlock.SetColor("_EmissionColor", cableEmission);
                    r.SetPropertyBlock(propertyBlock);
                }
            }
        }
    }
}
