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
            Color nodeColor = connected ? connectedColor : (sourceReady ? readyColor : disconnectedColor);
            Color emission = connected
                ? connectedColor * 1.9f
                : (sourceReady && network.CanConnect(this) ? readyColor * 0.9f : Color.black);

            if (statusLight != null)
            {
                statusLight.color = nodeColor;
                statusLight.intensity = connected ? 2.4f : (sourceReady ? 1.1f : 0.3f);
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
                Color cableColor = connected ? connectedColor : new Color(0.20f, 0.20f, 0.22f);
                Color cableEmission = connected ? connectedColor * 1.4f : Color.black;

                for (int i = 0; i < linkedCableRenderers.Length; i++)
                {
                    Renderer r = linkedCableRenderers[i];
                    if (r == null) continue;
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
