using System;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Offline interactive mini-game overlay integrated with GameStateManager.MiniGame.
    /// Provides two tactical mini-games built procedurally inside HUD_Canvas:
    ///   1. Signal Tuning & Frequency Lock (MilitaryRadioStation finale)
    ///   2. Power Relay Circuit Alignment (final power relay or locked military crate)
    /// </summary>
    public class MiniGameOverlayController : MonoBehaviour
    {
        private enum Mode
        {
            None = 0,
            SignalTuning = 1,
            RelayCircuit = 2
        }

        public static MiniGameOverlayController Instance { get; private set; }

        private Mode activeMode = Mode.None;
        private Action onCompletedCallback;
        private Action onCancelledCallback;

        private GameObject backdropPanel;

        // Signal Tuning widgets
        private GameObject signalPanel;
        private Text signalHeaderText;
        private Text signalStatusText;
        private Text frequencyValueText;
        private Text phaseValueText;
        private Text signalQualityText;
        private Slider frequencySlider;
        private Slider phaseSlider;
        private Slider matchMeterSlider;
        private Slider lockChargeSlider;
        private Image matchFillImage;
        private Button lockSignalButton;
        private float targetFreq;
        private float targetPhase;
        private float lockCharge01;
        private float driftSeed;

        // Relay Circuit widgets
        private GameObject relayPanel;
        private Text relayTitleText;
        private Text relayStatusText;
        private Text relayVoltageText;
        private Button[] relayButtons = new Button[3];
        private Text[] relayButtonLabels = new Text[3];
        private Image[] relayButtonImages = new Image[3];
        private bool[] switchStates = new bool[3];
        private int[] switchWeights = { 4, 5, 7 };
        private int targetVoltage = 12;

        private Font cachedFont;
        private bool uiBuilt;

        public bool IsOpen => activeMode != Mode.None;

        public static MiniGameOverlayController EnsureOnCanvas(Transform canvasTransform)
        {
            if (Instance != null)
            {
                Instance.EnsureBuilt();
                Instance.ForceClose(silent: true);
                return Instance;
            }

            MiniGameOverlayController existing = FindAnyObjectByType<MiniGameOverlayController>();
            if (existing != null)
            {
                Instance = existing;
                Instance.EnsureBuilt();
                Instance.ForceClose(silent: true);
                return existing;
            }

            if (canvasTransform == null)
            {
                Canvas canvas = FindAnyObjectByType<Canvas>();
                if (canvas != null)
                {
                    canvasTransform = canvas.transform;
                }
            }

            if (canvasTransform == null)
            {
                return null;
            }

            MiniGameOverlayController controller = canvasTransform.gameObject.AddComponent<MiniGameOverlayController>();
            Instance = controller;
            controller.EnsureBuilt();
            controller.ForceClose(silent: true);
            return controller;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            EnsureBuilt();
            ForceClose(silent: true);

            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged += HandleGameStateChanged;
            }
        }

        private void OnEnable()
        {
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged -= HandleGameStateChanged;
                GameStateManager.Instance.OnStateChanged += HandleGameStateChanged;
            }
        }

        private void OnDisable()
        {
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged -= HandleGameStateChanged;
            }
        }

        private void OnDestroy()
        {
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnStateChanged -= HandleGameStateChanged;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleGameStateChanged(GameState previous, GameState next)
        {
            // Never leave the tuning console on top of Victory / GameOver / fresh Exploring after Replay.
            if (next == GameState.Victory || next == GameState.GameOver || next == GameState.Paused)
            {
                ForceClose(silent: true);
            }
        }

        /// <summary>
        /// Hard-close used by Replay / Victory / scene boot so the overlay never blocks HUD buttons.
        /// </summary>
        public void ForceClose(bool silent = false)
        {
            activeMode = Mode.None;
            onCompletedCallback = null;
            onCancelledCallback = null;
            HideAll();

            if (!silent && GameStateManager.Instance != null && GameStateManager.Instance.IsInMiniGame)
            {
                GameStateManager.Instance.ExitMiniGame(GameState.Exploring);
            }
        }

        private void EnsureBuilt()
        {
            if (uiBuilt && backdropPanel != null)
            {
                return;
            }

            Transform parent = transform;
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = GetComponentInParent<Canvas>();
            }

            if (canvas != null)
            {
                parent = canvas.transform;
            }

            // Destroy any leftover duplicates from older double-build bugs
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child != null && child.name == "MiniGameBackdrop")
                {
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                }
            }

            BuildUI(parent);
            uiBuilt = true;
            HideAll();
        }

        public void OpenSignalTuning(Action onCompleted, Action onCancelled = null)
        {
            if (GameStateManager.Instance != null &&
                (GameStateManager.Instance.CurrentState == GameState.Victory ||
                 GameStateManager.Instance.CurrentState == GameState.GameOver))
            {
                return;
            }

            EnsureBuilt();

            onCompletedCallback = onCompleted;
            onCancelledCallback = onCancelled;
            activeMode = Mode.SignalTuning;

            driftSeed = Time.unscaledTime;
            targetFreq = 96.5f + Mathf.Sin(driftSeed * 1.7f) * 9.0f;
            targetPhase = 92f + Mathf.Cos(driftSeed * 2.1f) * 44f;
            lockCharge01 = 0f;

            if (frequencySlider != null) frequencySlider.SetValueWithoutNotify(84f);
            if (phaseSlider != null) phaseSlider.SetValueWithoutNotify(25f);
            if (lockChargeSlider != null) lockChargeSlider.value = 0f;

            backdropPanel.SetActive(true);
            signalPanel.SetActive(true);
            relayPanel.SetActive(false);
            backdropPanel.transform.SetAsLastSibling();

            GameStateManager.Instance?.EnterMiniGame();
            ProceduralSfx.PlayAtPoint("minigame_tick", Vector3.zero, 0.45f);
        }

        public void OpenRelayCircuit(string title, Action onCompleted, Action onCancelled = null)
        {
            if (GameStateManager.Instance != null &&
                (GameStateManager.Instance.CurrentState == GameState.Victory ||
                 GameStateManager.Instance.CurrentState == GameState.GameOver))
            {
                return;
            }

            EnsureBuilt();

            onCompletedCallback = onCompleted;
            onCancelledCallback = onCancelled;
            activeMode = Mode.RelayCircuit;

            int pattern = UnityEngine.Random.Range(0, 3);
            if (pattern == 0)
            {
                switchWeights = new[] { 5, 7, 3 };
                targetVoltage = 12;
                switchStates = new[] { false, false, true };
            }
            else if (pattern == 1)
            {
                switchWeights = new[] { 4, 6, 8 };
                targetVoltage = 14;
                switchStates = new[] { true, false, false };
            }
            else
            {
                switchWeights = new[] { 9, 4, 3 };
                targetVoltage = 12;
                switchStates = new[] { false, true, false };
            }

            if (relayTitleText != null)
            {
                relayTitleText.text = string.IsNullOrEmpty(title) ? "POWER RELAY ALIGNMENT" : title.ToUpperInvariant();
            }

            RefreshRelayVisuals();
            backdropPanel.SetActive(true);
            signalPanel.SetActive(false);
            relayPanel.SetActive(true);
            backdropPanel.transform.SetAsLastSibling();

            GameStateManager.Instance?.EnterMiniGame();
            ProceduralSfx.PlayAtPoint("minigame_tick", Vector3.zero, 0.45f);
        }

        public void CancelActiveMiniGame()
        {
            if (!IsOpen)
            {
                return;
            }

            Action cancel = onCancelledCallback;
            CloseInternal();
            ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.35f);
            cancel?.Invoke();
        }

        private void CompleteActiveMiniGame(string label)
        {
            Action complete = onCompletedCallback;
            CloseInternal();
            ProceduralSfx.PlayAtPoint("minigame_lock", Vector3.zero, 0.85f);
            FindAnyObjectByType<ObjectiveTracker>()?.NotifyMiniGameCompleted(label);
            complete?.Invoke();
        }

        private void CloseInternal()
        {
            activeMode = Mode.None;
            onCompletedCallback = null;
            onCancelledCallback = null;
            HideAll();
            GameStateManager.Instance?.ExitMiniGame(GameState.Exploring);
        }

        private void HideAll()
        {
            if (backdropPanel != null) backdropPanel.SetActive(false);
            if (signalPanel != null) signalPanel.SetActive(false);
            if (relayPanel != null) relayPanel.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            // Safety: if somehow still open during end screens, close immediately
            if (GameStateManager.Instance != null &&
                (GameStateManager.Instance.CurrentState == GameState.Victory ||
                 GameStateManager.Instance.CurrentState == GameState.GameOver))
            {
                ForceClose(silent: true);
                return;
            }

            if (ReadCancelPressed())
            {
                CancelActiveMiniGame();
                return;
            }

            if (activeMode == Mode.SignalTuning)
            {
                UpdateSignalTuning();
            }
            else if (activeMode == Mode.RelayCircuit)
            {
                UpdateRelayShortcuts();
            }
        }

        private void UpdateSignalTuning()
        {
            float freqStep = 14f * Time.unscaledDeltaTime;
            float phaseStep = 72f * Time.unscaledDeltaTime;

            if (ReadKeyHeld(KeyCode.A, KeyCode.LeftArrow) && frequencySlider != null)
            {
                frequencySlider.value = Mathf.Max(frequencySlider.minValue, frequencySlider.value - freqStep);
            }
            if (ReadKeyHeld(KeyCode.D, KeyCode.RightArrow) && frequencySlider != null)
            {
                frequencySlider.value = Mathf.Min(frequencySlider.maxValue, frequencySlider.value + freqStep);
            }
            if (ReadKeyHeld(KeyCode.S, KeyCode.DownArrow) && phaseSlider != null)
            {
                phaseSlider.value = Mathf.Max(phaseSlider.minValue, phaseSlider.value - phaseStep);
            }
            if (ReadKeyHeld(KeyCode.W, KeyCode.UpArrow) && phaseSlider != null)
            {
                phaseSlider.value = Mathf.Min(phaseSlider.maxValue, phaseSlider.value + phaseStep);
            }

            float freq = frequencySlider != null ? frequencySlider.value : 80f;
            float phase = phaseSlider != null ? phaseSlider.value : 0f;

            float currentTargetFreq = targetFreq + Mathf.Sin(Time.unscaledTime * 0.55f + driftSeed) * 1.4f;
            float freqDiff = Mathf.Abs(freq - currentTargetFreq);
            float phaseDiff = Mathf.Abs(phase - targetPhase);

            float freqScore = Mathf.Clamp01(1f - freqDiff / 16f);
            float phaseScore = Mathf.Clamp01(1f - phaseDiff / 68f);
            float match01 = freqScore * 0.58f + phaseScore * 0.42f;

            if (frequencyValueText != null)
            {
                string hint = freq < currentTargetFreq - 2f ? " (Go Higher)" : (freq > currentTargetFreq + 2f ? " (Go Lower)" : " (On Band!)");
                frequencyValueText.text = $"Carrier Frequency: {freq:0.0} MHz{hint}";
            }

            if (phaseValueText != null)
            {
                string hint = phase < targetPhase - 8f ? " (Increase Phase)" : (phase > targetPhase + 8f ? " (Decrease Phase)" : " (Phase Locked!)");
                phaseValueText.text = $"Antenna Phase: {Mathf.RoundToInt(phase)}°{hint}";
            }

            if (matchMeterSlider != null)
            {
                matchMeterSlider.value = match01;
            }

            bool inLockZone = match01 >= 0.86f;
            if (matchFillImage != null)
            {
                matchFillImage.color = inLockZone
                    ? new Color(0.18f, 0.96f, 0.46f)
                    : (match01 >= 0.6f ? new Color(0.98f, 0.78f, 0.22f) : new Color(0.92f, 0.28f, 0.22f));
            }

            if (inLockZone)
            {
                lockCharge01 = Mathf.Clamp01(lockCharge01 + Time.unscaledDeltaTime * 0.82f);
            }
            else
            {
                lockCharge01 = Mathf.Clamp01(lockCharge01 - Time.unscaledDeltaTime * 0.45f);
            }

            if (lockChargeSlider != null)
            {
                lockChargeSlider.value = lockCharge01;
            }

            if (signalQualityText != null)
            {
                signalQualityText.text = inLockZone
                    ? $"Signal Clarity: {Mathf.RoundToInt(match01 * 100f)}% — HOLDING LOCK ({Mathf.RoundToInt(lockCharge01 * 100f)}%)"
                    : $"Signal Clarity: {Mathf.RoundToInt(match01 * 100f)}% — Tune sliders to >= 86%";
            }

            if (signalStatusText != null)
            {
                signalStatusText.text = inLockZone
                    ? "RESCUE CARRIER ALIGNED! Hold steady or click [LOCK RESCUE SIGNAL]."
                    : "Adjust Carrier Frequency (A/D) & Antenna Phase (W/S) until clarity turns green.";
            }

            if (lockSignalButton != null)
            {
                lockSignalButton.interactable = inLockZone;
            }

            if (lockCharge01 >= 1f || (inLockZone && ReadConfirmPressed()))
            {
                CompleteActiveMiniGame("Rescue Frequency Lock");
            }
        }

        private void UpdateRelayShortcuts()
        {
            if (ReadNumberPressed(1)) ToggleRelaySwitch(0);
            if (ReadNumberPressed(2)) ToggleRelaySwitch(1);
            if (ReadNumberPressed(3)) ToggleRelaySwitch(2);
        }

        private void ToggleRelaySwitch(int index)
        {
            if (index < 0 || index >= switchStates.Length) return;
            switchStates[index] = !switchStates[index];
            ProceduralSfx.PlayAtPoint("minigame_tick", Vector3.zero, 0.55f);
            RefreshRelayVisuals();

            if (ComputeCurrentVoltage() == targetVoltage)
            {
                CompleteActiveMiniGame("Power Relay Alignment");
            }
        }

        private int ComputeCurrentVoltage()
        {
            int sum = 0;
            for (int i = 0; i < switchStates.Length; i++)
            {
                if (switchStates[i]) sum += switchWeights[i];
            }
            return sum;
        }

        private void RefreshRelayVisuals()
        {
            int current = ComputeCurrentVoltage();
            if (relayVoltageText != null)
            {
                relayVoltageText.text = $"OUTPUT: {current}V   /   TARGET: {targetVoltage}V";
                relayVoltageText.color = current == targetVoltage
                    ? new Color(0.32f, 1f, 0.52f)
                    : (current > targetVoltage ? new Color(1f, 0.45f, 0.35f) : new Color(1f, 0.88f, 0.42f));
            }

            if (relayStatusText != null)
            {
                relayStatusText.text = current == targetVoltage
                    ? "VOLTAGE MATCHED! Relay locked."
                    : $"Toggle Breakers [1] [2] [3] so active relays sum to exactly {targetVoltage}V.";
            }

            for (int i = 0; i < 3; i++)
            {
                bool on = switchStates[i];
                if (relayButtonLabels[i] != null)
                {
                    char letter = (char)('A' + i);
                    relayButtonLabels[i].text = $"[{i + 1}] RELAY {letter}\n+{(on ? switchWeights[i] : 0)}V ({(on ? "ON" : $"OFF: +{switchWeights[i]}V")})";
                }

                if (relayButtonImages[i] != null)
                {
                    relayButtonImages[i].color = on
                        ? new Color(0.16f, 0.62f, 0.36f, 1f)
                        : new Color(0.22f, 0.26f, 0.32f, 1f);
                }
            }
        }

        private void BuildUI(Transform parent)
        {
            backdropPanel = CreatePanel(parent, "MiniGameBackdrop", Vector2.zero, Vector2.one, new Color(0.01f, 0.03f, 0.06f, 0.78f), true);

            signalPanel = CreatePanel(backdropPanel.transform, "SignalTuningPanel", new Vector2(0.22f, 0.17f), new Vector2(0.78f, 0.84f), new Color(0.06f, 0.11f, 0.16f, 0.97f), true);
            signalHeaderText = CreateText(signalPanel.transform, "Title", new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.96f), 30, TextAnchor.MiddleCenter, FontStyle.Bold);
            signalHeaderText.text = "MILITARY RADIO — SIGNAL TUNING CONSOLE";
            signalHeaderText.color = new Color(0.48f, 0.96f, 0.68f);

            signalStatusText = CreateText(signalPanel.transform, "Status", new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.84f), 19, TextAnchor.MiddleCenter, FontStyle.Normal);
            signalStatusText.color = new Color(0.92f, 0.94f, 0.98f);

            frequencyValueText = CreateText(signalPanel.transform, "FreqLabel", new Vector2(0.08f, 0.63f), new Vector2(0.92f, 0.71f), 20, TextAnchor.MiddleLeft, FontStyle.Bold);
            frequencySlider = CreateSlider(signalPanel.transform, "FrequencySlider", new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.62f), 80f, 120f, new Color(0.25f, 0.76f, 1f));

            phaseValueText = CreateText(signalPanel.transform, "PhaseLabel", new Vector2(0.08f, 0.45f), new Vector2(0.92f, 0.53f), 20, TextAnchor.MiddleLeft, FontStyle.Bold);
            phaseSlider = CreateSlider(signalPanel.transform, "PhaseSlider", new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.44f), 0f, 180f, new Color(0.95f, 0.74f, 0.28f));

            signalQualityText = CreateText(signalPanel.transform, "QualityLabel", new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.35f), 19, TextAnchor.MiddleLeft, FontStyle.Bold);
            matchMeterSlider = CreateSlider(signalPanel.transform, "MatchMeter", new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.27f), 0f, 1f, new Color(0.92f, 0.28f, 0.22f), interactable: false);
            matchFillImage = matchMeterSlider.fillRect != null ? matchMeterSlider.fillRect.GetComponent<Image>() : null;

            lockChargeSlider = CreateSlider(signalPanel.transform, "LockChargeMeter", new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.195f), 0f, 1f, new Color(0.22f, 0.96f, 0.55f), interactable: false);

            GameObject lockBtnGo = CreatePanel(signalPanel.transform, "LockSignalButton", new Vector2(0.10f, 0.04f), new Vector2(0.58f, 0.13f), new Color(0.14f, 0.58f, 0.34f, 1f), true);
            lockSignalButton = lockBtnGo.AddComponent<Button>();
            lockSignalButton.targetGraphic = lockBtnGo.GetComponent<Image>();
            CreateText(lockBtnGo.transform, "Label", Vector2.zero, Vector2.one, 21, TextAnchor.MiddleCenter, FontStyle.Bold).text = "LOCK RESCUE SIGNAL [Space]";
            lockSignalButton.onClick.AddListener(() =>
            {
                if (activeMode == Mode.SignalTuning && matchMeterSlider != null && matchMeterSlider.value >= 0.86f)
                {
                    CompleteActiveMiniGame("Rescue Frequency Lock");
                }
            });

            GameObject sigCancelGo = CreatePanel(signalPanel.transform, "CancelButton", new Vector2(0.64f, 0.04f), new Vector2(0.90f, 0.13f), new Color(0.38f, 0.22f, 0.22f, 1f), true);
            Button sigCancelBtn = sigCancelGo.AddComponent<Button>();
            sigCancelBtn.targetGraphic = sigCancelGo.GetComponent<Image>();
            CreateText(sigCancelGo.transform, "Label", Vector2.zero, Vector2.one, 20, TextAnchor.MiddleCenter, FontStyle.Bold).text = "Back [Esc]";
            sigCancelBtn.onClick.AddListener(CancelActiveMiniGame);

            relayPanel = CreatePanel(backdropPanel.transform, "RelayCircuitPanel", new Vector2(0.24f, 0.23f), new Vector2(0.76f, 0.77f), new Color(0.06f, 0.10f, 0.15f, 0.97f), true);
            relayTitleText = CreateText(relayPanel.transform, "Title", new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.95f), 30, TextAnchor.MiddleCenter, FontStyle.Bold);
            relayTitleText.color = new Color(1f, 0.82f, 0.32f);

            relayVoltageText = CreateText(relayPanel.transform, "Voltage", new Vector2(0.08f, 0.64f), new Vector2(0.92f, 0.78f), 28, TextAnchor.MiddleCenter, FontStyle.Bold);
            relayStatusText = CreateText(relayPanel.transform, "Status", new Vector2(0.06f, 0.52f), new Vector2(0.94f, 0.63f), 19, TextAnchor.MiddleCenter, FontStyle.Normal);

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float xMin = 0.07f + i * 0.30f;
                float xMax = xMin + 0.26f;
                GameObject btnGo = CreatePanel(relayPanel.transform, $"RelayBtn_{i}", new Vector2(xMin, 0.22f), new Vector2(xMax, 0.48f), new Color(0.22f, 0.26f, 0.32f, 1f), true);
                Button btn = btnGo.AddComponent<Button>();
                Image img = btnGo.GetComponent<Image>();
                btn.targetGraphic = img;
                Text lbl = CreateText(btnGo.transform, "Label", Vector2.zero, Vector2.one, 20, TextAnchor.MiddleCenter, FontStyle.Bold);
                btn.onClick.AddListener(() => ToggleRelaySwitch(idx));

                relayButtons[i] = btn;
                relayButtonImages[i] = img;
                relayButtonLabels[i] = lbl;
            }

            GameObject relayCancelGo = CreatePanel(relayPanel.transform, "CancelButton", new Vector2(0.34f, 0.05f), new Vector2(0.66f, 0.15f), new Color(0.38f, 0.22f, 0.22f, 1f), true);
            Button relayCancelBtn = relayCancelGo.AddComponent<Button>();
            relayCancelBtn.targetGraphic = relayCancelGo.GetComponent<Image>();
            CreateText(relayCancelGo.transform, "Label", Vector2.zero, Vector2.one, 20, TextAnchor.MiddleCenter, FontStyle.Bold).text = "Cancel [Esc]";
            relayCancelBtn.onClick.AddListener(CancelActiveMiniGame);

            HideAll();
        }

        private GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color, bool raycastTarget)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycastTarget;
            return go;
        }

        private Text CreateText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, int fontSize, TextAnchor align, FontStyle style)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = new Vector2(10f, 4f);
            rt.offsetMax = new Vector2(-10f, -4f);
            Text text = go.AddComponent<Text>();
            if (cachedFont == null)
            {
                cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (cachedFont == null) cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                if (cachedFont == null) cachedFont = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Segoe UI", "Helvetica" }, fontSize);
            }

            text.font = cachedFont;
            text.fontSize = fontSize;
            text.alignment = align;
            text.fontStyle = style;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private Slider CreateSlider(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, float min, float max, Color fillColor, bool interactable = true)
        {
            GameObject root = CreatePanel(parent, name, anchorMin, anchorMax, new Color(0.12f, 0.16f, 0.22f, 1f), interactable);
            Slider slider = root.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.interactable = interactable;

            GameObject fillArea = CreatePanel(root.transform, "Fill Area", new Vector2(0.01f, 0.14f), new Vector2(0.99f, 0.86f), new Color(0f, 0f, 0f, 0f), false);
            GameObject fill = CreatePanel(fillArea.transform, "Fill", Vector2.zero, Vector2.one, fillColor, false);
            slider.fillRect = fill.GetComponent<RectTransform>();

            if (interactable)
            {
                GameObject handleArea = CreatePanel(root.transform, "Handle Slide Area", new Vector2(0.02f, 0f), new Vector2(0.98f, 1f), new Color(0f, 0f, 0f, 0f), false);
                GameObject handle = CreatePanel(handleArea.transform, "Handle", new Vector2(0f, 0f), new Vector2(0f, 1f), Color.white, true);
                RectTransform handleRt = handle.GetComponent<RectTransform>();
                handleRt.sizeDelta = new Vector2(22f, 0f);
                slider.handleRect = handleRt;
                slider.targetGraphic = handle.GetComponent<Image>();
            }

            return slider;
        }

        private static bool ReadCancelPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;
#endif
            return Input.GetKeyDown(KeyCode.Escape);
        }

        private static bool ReadConfirmPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)) return true;
#endif
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
        }

        private static bool ReadKeyHeld(KeyCode a, KeyCode b)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (a == KeyCode.A && (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)) return true;
                if (a == KeyCode.D && (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)) return true;
                if (a == KeyCode.S && (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)) return true;
                if (a == KeyCode.W && (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)) return true;
            }
#endif
            return Input.GetKey(a) || Input.GetKey(b);
        }

        private static bool ReadNumberPressed(int num)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (num == 1 && Keyboard.current.digit1Key.wasPressedThisFrame) return true;
                if (num == 2 && Keyboard.current.digit2Key.wasPressedThisFrame) return true;
                if (num == 3 && Keyboard.current.digit3Key.wasPressedThisFrame) return true;
            }
#endif
            return num switch
            {
                1 => Input.GetKeyDown(KeyCode.Alpha1),
                2 => Input.GetKeyDown(KeyCode.Alpha2),
                3 => Input.GetKeyDown(KeyCode.Alpha3),
                _ => false
            };
        }
    }
}
