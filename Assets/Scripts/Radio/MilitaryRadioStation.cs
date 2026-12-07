using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Core Military Radio: requires powered cable network + missing repair items, then transmits to 100%.
    /// </summary>
    public class MilitaryRadioStation : MonoBehaviour, IInteractable
    {
        [Header("Dependencies")]
        [SerializeField] private PowerCableNetwork powerNetwork;
        [SerializeField] private List<ItemId> requiredItems = new List<ItemId>
        {
            ItemId.RadioModule,
            ItemId.PowerCell
        };
        [SerializeField] private bool consumeRequiredItems = true;

        [Header("Transmission")]
        [SerializeField] private float transmitSeconds = 6f;
        [SerializeField, Range(0f, 1f)] private float signalProgress;
        [SerializeField] private bool autoTransmitWhenReady = true;
        [SerializeField] private bool requireTuningMiniGame = true;

        [Header("Visual Feedback")]
        [SerializeField] private Light statusLight;
        [SerializeField] private Renderer statusIndicatorRenderer;
        [SerializeField] private GameObject victoryBeaconRoot;

        [Header("Prompts")]
        [SerializeField] private string needsPowerPrompt = "Radio Offline — Restore Generator & Power Cables";
        [SerializeField] private string needsPartsPrompt = "Repair Military Radio (Needs Radio Module & Power Cell) [E]";
        [SerializeField] private string needsTuningPrompt = "Align Frequency & Transmit Rescue Signal [E]";
        [SerializeField] private string readyPrompt = "Transmit Rescue Signal [E]";
        [SerializeField] private string transmittingPrompt = "Transmitting Rescue Signal...";
        [SerializeField] private string completePrompt = "Rescue Signal Sent!";

        private bool partsInstalled;
        private bool signalTuned;
        private bool transmitting;
        private bool completed;
        private MaterialPropertyBlock propertyBlock;

        public float SignalProgress => signalProgress;
        public bool IsReadyToTransmit => partsInstalled && IsPowered && !completed;
        public bool IsPowered => powerNetwork != null && powerNetwork.HasPower;
        public bool IsPartsInstalled => partsInstalled;

        public event System.Action<float> OnSignalProgressChanged;
        public event System.Action OnTransmissionCompleted;

        public string InteractionPrompt
        {
            get
            {
                if (completed)
                {
                    return completePrompt;
                }

                if (transmitting)
                {
                    return transmittingPrompt;
                }

                if (!IsPowered)
                {
                    return needsPowerPrompt;
                }

                if (!partsInstalled)
                {
                    return needsPartsPrompt;
                }

                if (requireTuningMiniGame && !signalTuned)
                {
                    return needsTuningPrompt;
                }

                return readyPrompt;
            }
        }

        private void Awake()
        {
            if (powerNetwork == null)
            {
                powerNetwork = FindAnyObjectByType<PowerCableNetwork>();
            }

            UpdateVisualState();
        }

        private void OnEnable()
        {
            if (powerNetwork != null)
            {
                powerNetwork.OnPowerRestored += HandlePowerRestored;
            }
        }

        private void OnDisable()
        {
            if (powerNetwork != null)
            {
                powerNetwork.OnPowerRestored -= HandlePowerRestored;
            }
        }

        public void BindPowerNetwork(PowerCableNetwork network)
        {
            if (powerNetwork != null)
            {
                powerNetwork.OnPowerRestored -= HandlePowerRestored;
            }

            powerNetwork = network;

            if (isActiveAndEnabled && powerNetwork != null)
            {
                powerNetwork.OnPowerRestored += HandlePowerRestored;
            }

            UpdateVisualState();
        }

        public void BindVisuals(Light lightRef, Renderer indicator, GameObject victoryBeacon = null)
        {
            statusLight = lightRef;
            statusIndicatorRenderer = indicator;
            victoryBeaconRoot = victoryBeacon;
            if (victoryBeaconRoot != null) victoryBeaconRoot.SetActive(completed);
            UpdateVisualState();
        }

        public void SetRequiredItems(params ItemId[] items)
        {
            requiredItems.Clear();
            if (items != null)
            {
                requiredItems.AddRange(items);
            }
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (completed || transmitting || interactor == null)
            {
                return false;
            }

            return true;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (completed || transmitting)
            {
                return;
            }

            if (!IsPowered)
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                    "No power! Start the Generator with a Fuse and connect all Power Cable Nodes.", 3f);
                return;
            }

            if (!partsInstalled)
            {
                TryInstallParts(interactor);
                return;
            }

            StartTuningOrTransmit();
        }

        private void StartTuningOrTransmit()
        {
            if (requireTuningMiniGame && !signalTuned)
            {
                MiniGameOverlayController overlay = MiniGameOverlayController.EnsureOnCanvas(null);
                if (overlay != null)
                {
                    overlay.OpenSignalTuning(
                        onCompleted: () =>
                        {
                            signalTuned = true;
                            BeginTransmission();
                        },
                        onCancelled: () =>
                        {
                            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                                "Frequency tuning paused. Press [E] on the Military Radio when ready to lock the rescue carrier.", 2.8f);
                        });
                    return;
                }
            }

            BeginTransmission();
        }

        private void TryInstallParts(PlayerInteractor interactor)
        {
            if (interactor.Inventory == null)
            {
                return;
            }

            if (!interactor.Inventory.HasAll(requiredItems))
            {
                System.Text.StringBuilder missing = new System.Text.StringBuilder("Missing parts: ");
                bool first = true;
                for (int i = 0; i < requiredItems.Count; i++)
                {
                    if (!interactor.Inventory.HasItem(requiredItems[i]))
                    {
                        if (!first) missing.Append(", ");
                        missing.Append(CollectibleItem.FormatItemName(requiredItems[i]));
                        first = false;
                    }
                }

                missing.Append(". Search Wooden Crates across the island!");
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(missing.ToString(), 3.2f);
                return;
            }

            if (consumeRequiredItems)
            {
                for (int i = 0; i < requiredItems.Count; i++)
                {
                    interactor.Inventory.RemoveItem(requiredItems[i]);
                }
            }

            partsInstalled = true;
            UpdateVisualState();
            FindAnyObjectByType<ObjectiveTracker>()?.NotifyRadioRepaired();
            Debug.Log("[MilitaryRadioStation] Parts installed.");

            if (autoTransmitWhenReady)
            {
                StartTuningOrTransmit();
            }
        }

        public void BeginTransmission()
        {
            if (!IsReadyToTransmit || transmitting)
            {
                return;
            }

            StartCoroutine(TransmitRoutine());
        }

        private IEnumerator TransmitRoutine()
        {
            transmitting = true;
            signalProgress = 0f;
            OnSignalProgressChanged?.Invoke(signalProgress);

            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.BeginSignalTransmission();
            }

            float elapsed = 0f;
            float duration = Mathf.Max(0.5f, transmitSeconds);
            float beepTimer = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                beepTimer += Time.deltaTime;
                if (beepTimer >= 0.85f)
                {
                    beepTimer = 0f;
                    ProceduralSfx.PlayAtPoint("radio_beep", transform.position, 0.5f);
                    ProceduralVfxFactory.SpawnBurst(
                        "VFX_RadioPulse",
                        transform.position + Vector3.up * 2.5f,
                        new Color(0.25f, 1f, 0.65f, 0.95f),
                        new Color(0.15f, 0.82f, 1f, 0.75f),
                        count: 14, minSpeed: 1.5f, maxSpeed: 4.5f,
                        minSize: 0.06f, maxSize: 0.14f, lifetime: 0.55f, gravity: -0.3f, radius: 0.25f);
                }

                signalProgress = Mathf.Clamp01(elapsed / duration);
                OnSignalProgressChanged?.Invoke(signalProgress);
                UpdateVisualState(pulse: Mathf.PingPong(elapsed * 4f, 1f));
                yield return null;
            }

            signalProgress = 1f;
            OnSignalProgressChanged?.Invoke(signalProgress);
            transmitting = false;
            completed = true;
            if (victoryBeaconRoot != null) victoryBeaconRoot.SetActive(true);
            UpdateVisualState();
            ProceduralSfx.PlayAtPoint("victory", transform.position, 0.85f);
            ProceduralVfxFactory.SpawnBurst(
                "VFX_VictoryFlare",
                transform.position + Vector3.up * 2.9f,
                new Color(0.32f, 1f, 0.58f, 1f),
                new Color(1f, 0.88f, 0.35f, 0.9f),
                count: 42, minSpeed: 4.5f, maxSpeed: 12.5f,
                minSize: 0.12f, maxSize: 0.34f, lifetime: 1.8f, gravity: -0.6f, radius: 0.4f);
            OnTransmissionCompleted?.Invoke();

            FindAnyObjectByType<ObjectiveTracker>()?.NotifyVictory();
            FindAnyObjectByType<GameHUD>()?.RefreshEndScreenStats();
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.TriggerVictory();
            }
        }

        private void HandlePowerRestored()
        {
            UpdateVisualState();
            FindAnyObjectByType<ObjectiveTracker>()?.NotifyPowerRestored();
        }

        private void UpdateVisualState(float pulse = 1f)
        {
            Color c;
            float intensity;
            if (completed)
            {
                c = new Color(0.2f, 1f, 0.45f);
                intensity = 4f;
            }
            else if (transmitting)
            {
                c = new Color(0.2f, 0.9f, 1f);
                intensity = Mathf.Lerp(1.5f, 4.5f, pulse);
            }
            else if (IsPowered)
            {
                c = partsInstalled ? new Color(0.2f, 0.9f, 1f) : new Color(1f, 0.72f, 0.15f);
                intensity = 2.2f;
            }
            else
            {
                c = new Color(0.95f, 0.25f, 0.15f);
                intensity = 1.1f;
            }

            if (statusLight != null)
            {
                statusLight.color = c;
                statusLight.intensity = intensity;
            }

            if (statusIndicatorRenderer != null)
            {
                if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
                statusIndicatorRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_BaseColor", c);
                propertyBlock.SetColor("_Color", c);
                propertyBlock.SetColor("_EmissionColor", c * intensity);
                statusIndicatorRenderer.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
