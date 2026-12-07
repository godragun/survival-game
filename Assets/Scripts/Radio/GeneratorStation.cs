using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Interactive island Generator that requires a Fuse to energize the Power Cable Network.
    /// </summary>
    public class GeneratorStation : MonoBehaviour, IInteractable
    {
        [Header("Dependencies")]
        [SerializeField] private PowerCableNetwork powerNetwork;
        [SerializeField] private ItemId requiredItem = ItemId.Fuse;
        [SerializeField] private bool consumeItem = true;

        [Header("Visual Feedback")]
        [SerializeField] private Light statusLight;
        [SerializeField] private Renderer indicatorRenderer;
        [SerializeField] private Color offlineColor = new Color(0.95f, 0.28f, 0.12f);
        [SerializeField] private Color onlineColor = new Color(0.18f, 0.95f, 0.42f);

        private bool isRunning;
        private MaterialPropertyBlock propertyBlock;

        public bool IsRunning => isRunning;

        public string InteractionPrompt
        {
            get
            {
                if (isRunning)
                {
                    return "Generator Online — Follow & Connect Power Cables";
                }

                return requiredItem != ItemId.None
                    ? $"Start Generator (Requires {CollectibleItem.FormatItemName(requiredItem)}) [E]"
                    : "Start Generator [E]";
            }
        }

        private void Awake()
        {
            if (powerNetwork == null)
            {
                powerNetwork = FindAnyObjectByType<PowerCableNetwork>();
            }

            ApplyVisual();
        }

        public void Bind(PowerCableNetwork network, Light lightRef, Renderer indicator)
        {
            powerNetwork = network;
            statusLight = lightRef;
            indicatorRenderer = indicator;
            ApplyVisual();
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return !isRunning && interactor != null;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (isRunning || interactor == null)
            {
                return;
            }

            if (requiredItem != ItemId.None)
            {
                if (interactor.Inventory == null || !interactor.Inventory.HasItem(requiredItem))
                {
                    FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                        $"Generator needs a {CollectibleItem.FormatItemName(requiredItem)}. Break open Wooden Crates to find one!", 3f);
                    return;
                }

                if (consumeItem)
                {
                    interactor.Inventory.RemoveItem(requiredItem);
                }
            }

            isRunning = true;
            ProceduralSfx.PlayAtPoint("generator_on", transform.position, 0.85f);
            ProceduralVfxFactory.SpawnElectricArcBurst(transform.position + Vector3.up * 1.15f);
            FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-0.9f, 0f, 0.5f);
            ApplyVisual();

            if (powerNetwork != null)
            {
                powerNetwork.SetSourcePowered(true);
            }

            FindAnyObjectByType<ObjectiveTracker>()?.NotifyGeneratorStarted();
        }

        private void ApplyVisual()
        {
            Color c = isRunning ? onlineColor : offlineColor;
            if (statusLight != null)
            {
                statusLight.color = c;
                statusLight.intensity = isRunning ? 3.2f : 1.6f;
            }

            if (indicatorRenderer != null)
            {
                if (propertyBlock == null)
                {
                    propertyBlock = new MaterialPropertyBlock();
                }

                indicatorRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_BaseColor", c);
                propertyBlock.SetColor("_Color", c);
                propertyBlock.SetColor("_EmissionColor", c * (isRunning ? 2.4f : 0.8f));
                indicatorRenderer.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
