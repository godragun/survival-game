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
        [SerializeField] private Renderer[] deskAccentRenderers;
        [SerializeField] private Light[] deskAccentLights;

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

            // Require core island radio parts + Ancient Signal Rod (Last Signal Relic) from Dragon's Rest Vault
            EnsureRequiredPart(ItemId.RadioModule);
            EnsureRequiredPart(ItemId.PowerCell);
            EnsureRequiredPart(ItemId.AncientSignalCore);
            if (requiredItems != null)
            {
                requiredItems.Remove(ItemId.CableConnector);
            }

            UpdateVisualState();
        }

        private void EnsureRequiredPart(ItemId id)
        {
            if (requiredItems != null && !requiredItems.Contains(id))
            {
                requiredItems.Add(id);
            }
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
            AutoBindDeskAccents();
            UpdateVisualState();
        }

        private void AutoBindDeskAccents()
        {
            if (deskAccentRenderers != null && deskAccentRenderers.Length > 0) return;

            var renderers = new System.Collections.Generic.List<Renderer>();
            var lights = new System.Collections.Generic.List<Light>();
            Transform[] children = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                Transform t = children[i];
                if (t == null) continue;
                string n = t.name;
                if (n.Contains("Amp") || n.Contains("Battery") || n.Contains("Module") ||
                    n.Contains("SignalMast") || n.Contains("DeskLamp") || n.Contains("RadioAccent"))
                {
                    Renderer r = t.GetComponentInChildren<Renderer>();
                    if (r != null) renderers.Add(r);
                    Light l = t.GetComponentInChildren<Light>();
                    if (l != null) lights.Add(l);
                }
            }

            deskAccentRenderers = renderers.ToArray();
            deskAccentLights = lights.ToArray();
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

                missing.Append(missing.ToString().Contains("Ancient Signal")
                    ? ". Slay the Last Dragon in Dragon's Rest Dungeon, open the Small Golden Treasure, and claim the Ancient Signal Rod (Last Signal Relic)!"
                    : ". Search Wooden Crates across the island!");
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
            AutoBindDeskAccents();
            SpawnInstalledRelicRodVisual();
            UpdateVisualState();
            ProceduralVfxFactory.SpawnElectricArcBurst(transform.position + Vector3.up * 1.1f);
            ProceduralSfx.PlayAtPoint("cable_connect", transform.position, 0.55f);
            FindAnyObjectByType<ObjectiveTracker>()?.NotifyRadioRepaired();
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                "Radio Module, Power Cell & Ancient Signal Rod installed! Tune frequency [E] to transmit!", 3.2f);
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

            LighthouseBeaconRotor lighthouse = FindAnyObjectByType<LighthouseBeaconRotor>();
            lighthouse?.SetSignalSurge(true);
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
                        count: 16, minSpeed: 1.5f, maxSpeed: 4.8f,
                        minSize: 0.06f, maxSize: 0.16f, lifetime: 0.62f, gravity: -0.35f, radius: 0.25f, additive: true);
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
                new Color(1f, 0.88f, 0.35f, 0.95f),
                count: 46, minSpeed: 4.5f, maxSpeed: 13.5f,
                minSize: 0.14f, maxSize: 0.38f, lifetime: 2.0f, gravity: -0.65f, radius: 0.45f, additive: true);
            ProceduralVfxFactory.SpawnShockwaveRing(
                "VFX_VictoryShockwave",
                transform.position + Vector3.up * 2.2f,
                new Color(0.35f, 1f, 0.75f, 0.95f),
                new Color(0.95f, 0.92f, 0.35f, 0.85f),
                speed: 7.5f,
                size: 0.45f);
            OnTransmissionCompleted?.Invoke();

            FindAnyObjectByType<ObjectiveTracker>()?.NotifyVictory();
            FindAnyObjectByType<GameHUD>()?.RefreshEndScreenStats();
            RescueEndingDirector.EnsureInScene().PlayEndingSequence(transform.position, () =>
            {
                if (GameStateManager.Instance != null)
                {
                    GameStateManager.Instance.TriggerVictory();
                }
            });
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

            // Desk / kit accents light up as parts install and transmission progresses
            if (deskAccentRenderers != null)
            {
                if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
                Color accent = partsInstalled || transmitting || completed
                    ? c
                    : (IsPowered ? new Color(0.85f, 0.55f, 0.12f) : new Color(0.25f, 0.22f, 0.2f));
                float accentEm = (partsInstalled || transmitting || completed) ? intensity * 0.65f : (IsPowered ? 0.55f : 0.05f);
                for (int i = 0; i < deskAccentRenderers.Length; i++)
                {
                    Renderer r = deskAccentRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(propertyBlock);
                    propertyBlock.SetColor("_BaseColor", accent);
                    propertyBlock.SetColor("_Color", accent);
                    propertyBlock.SetColor("_EmissionColor", accent * accentEm);
                    r.SetPropertyBlock(propertyBlock);
                }
            }

            if (deskAccentLights != null)
            {
                for (int i = 0; i < deskAccentLights.Length; i++)
                {
                    Light l = deskAccentLights[i];
                    if (l == null) continue;
                    l.color = c;
                    l.intensity = (partsInstalled || transmitting || completed)
                        ? Mathf.Lerp(1.2f, intensity, pulse)
                        : (IsPowered ? 0.6f : 0.15f);
                }
            }
        }

        private void SpawnInstalledRelicRodVisual()
        {
            if (transform.Find("Installed_AncientSignalRod") != null) return;
            GameObject rodRoot = new GameObject("Installed_AncientSignalRod");
            rodRoot.transform.SetParent(transform, false);
            rodRoot.transform.localPosition = new Vector3(0.42f, 1.12f, 0.08f);

            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material goldMat = new Material(s);
            goldMat.color = new Color(1f, 0.82f, 0.18f);
            goldMat.SetFloat("_Metallic", 0.92f);
            goldMat.SetFloat("_Smoothness", 0.85f);

            Material cyanGlow = new Material(s);
            cyanGlow.color = new Color(0.24f, 0.92f, 1f);
            if (cyanGlow.HasProperty("_EmissionColor"))
            {
                cyanGlow.EnableKeyword("_EMISSION");
                cyanGlow.SetColor("_EmissionColor", new Color(0.20f, 0.88f, 1f) * 2.2f);
            }

            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "RelicShaft";
            shaft.transform.SetParent(rodRoot.transform, false);
            shaft.transform.localScale = new Vector3(0.06f, 0.42f, 0.06f);
            Collider sc = shaft.GetComponent<Collider>(); if (sc != null) Destroy(sc);
            shaft.GetComponent<Renderer>().sharedMaterial = goldMat;

            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "RelicTip";
            orb.transform.SetParent(rodRoot.transform, false);
            orb.transform.localPosition = new Vector3(0f, 0.44f, 0f);
            orb.transform.localScale = Vector3.one * 0.20f;
            Collider oc = orb.GetComponent<Collider>(); if (oc != null) Destroy(oc);
            orb.GetComponent<Renderer>().sharedMaterial = cyanGlow;

            Light gl = rodRoot.AddComponent<Light>();
            gl.type = LightType.Point;
            gl.color = new Color(0.32f, 0.92f, 1f);
            gl.range = 6.5f;
            gl.intensity = 2.6f;
            gl.shadows = LightShadows.None;
        }
    }
}
