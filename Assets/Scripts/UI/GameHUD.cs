using UnityEngine;
using UnityEngine.UI;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Full offline HUD: objective card, toast layer, prompt, parts/cable/safety bar, signal progress,
    /// Pause panel (P/Esc), Victory panel (Replay), and GameOver panel (Retry).
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ObjectiveTracker objectiveTracker;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private MilitaryRadioStation radioStation;
        [SerializeField] private GeneratorStation generatorStation;
        [SerializeField] private PowerCableNetwork powerNetwork;
        [SerializeField] private GameStateManager gameStateManager;
        [SerializeField] private FirstPersonPlayerController playerController;
        [SerializeField] private PlayerHealth playerHealth;

        [Header("HUD Widgets")]
        [SerializeField] private Text chapterText;
        [SerializeField] private Text objectiveText;
        [SerializeField] private Text toastText;
        [SerializeField] private Text promptText;
        [SerializeField] private Text inventoryText;
        [SerializeField] private Text controlsHintText;
        [SerializeField] private Slider signalSlider;
        [SerializeField] private Text signalLabel;
        [SerializeField] private Slider oxygenSlider;
        [SerializeField] private Text oxygenLabel;
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Text healthLabel;
        [SerializeField] private Slider staminaSlider;
        [SerializeField] private Image damageFlashImage;
        [SerializeField] private GameObject underwaterTint;
        [SerializeField] private GameObject gameplayHudRoot;

        private Image hitmarkerImage;
        private float hitmarkerTimer;
        private Color hitmarkerBaseColor = Color.white;
        private float promptPulse;
        private CanvasGroup pauseGroup;
        private CanvasGroup victoryGroup;
        private CanvasGroup gameOverGroup;
        private float pauseAlpha;
        private float victoryAlpha;
        private float gameOverAlpha;

        [Header("End & Pause Screens")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Text victoryStatsText;
        [SerializeField] private Button pauseResumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button victoryReplayButton;
        [SerializeField] private Button gameOverRetryButton;

        private void Awake()
        {
            AutoWire();
            EnsurePanelGroups();
            HookEvents();
            RefreshStaticVisibility(GameStateManager.Instance != null
                ? GameStateManager.Instance.CurrentState
                : GameState.Exploring);
        }

        private void OnDestroy()
        {
            UnhookEvents();
        }

        private void Update()
        {
            if (chapterText != null && objectiveTracker != null)
            {
                Transform playerTf = playerController != null ? playerController.transform : null;
                string nav = objectiveTracker.BuildNavigationHint(playerTf, inventory, generatorStation, powerNetwork, radioStation);
                DayNightCycle dayNight = FindAnyObjectByType<DayNightCycle>();
                string clock = dayNight != null ? $"   |   {dayNight.PhaseLabel}" : string.Empty;
                chapterText.text = string.IsNullOrEmpty(nav)
                    ? $"{objectiveTracker.CurrentChapterTitle}{clock}"
                    : $"{objectiveTracker.CurrentChapterTitle}   |   {nav}{clock}";
            }

            if (objectiveText != null && objectiveTracker != null)
            {
                string contract = ArchipelagoQuestManager.Instance != null
                    ? ArchipelagoQuestManager.Instance.BuildActiveContractBanner()
                    : string.Empty;
                objectiveText.text = string.IsNullOrEmpty(contract)
                    ? objectiveTracker.CurrentObjective
                    : $"{objectiveTracker.CurrentObjective}   •   [{contract}]";
            }

            // Separate toast layer so chapter objectives stay readable during cues
            if (toastText != null && objectiveTracker != null)
            {
                bool showToast = objectiveTracker.HasTransientMessage;
                toastText.enabled = showToast;
                if (showToast)
                {
                    toastText.text = objectiveTracker.TransientMessage;
                }

                if (toastText.transform.parent != null && toastText.transform.parent.name == "ToastBackground")
                {
                    toastText.transform.parent.gameObject.SetActive(showToast);
                }
            }
            else if (objectiveText != null && objectiveTracker != null && objectiveTracker.HasTransientMessage)
            {
                // Fallback if toast widget wasn't wired (older scenes)
                objectiveText.text = objectiveTracker.TransientMessage;
            }

            if (promptText != null)
            {
                string prompt = playerInteractor != null ? playerInteractor.CurrentPrompt : string.Empty;
                bool hasPrompt = !string.IsNullOrEmpty(prompt);
                promptText.text = prompt;
                promptText.enabled = hasPrompt;
                promptPulse = hasPrompt
                    ? Mathf.MoveTowards(promptPulse, 1f, Time.unscaledDeltaTime * 6f)
                    : Mathf.MoveTowards(promptPulse, 0f, Time.unscaledDeltaTime * 8f);

                if (promptText.transform.parent != null && promptText.transform.parent.name == "PromptBackground")
                {
                    GameObject bg = promptText.transform.parent.gameObject;
                    bg.SetActive(hasPrompt || promptPulse > 0.01f);
                    CanvasGroup cg = bg.GetComponent<CanvasGroup>();
                    if (cg == null) cg = bg.AddComponent<CanvasGroup>();
                    cg.alpha = promptPulse;
                    bg.transform.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, promptPulse);
                }
            }

            if (inventoryText != null && objectiveTracker != null)
            {
                inventoryText.text = objectiveTracker.BuildInventorySummary(inventory, generatorStation, powerNetwork);
            }

            if (controlsHintText != null)
            {
                bool inBoat = playerController != null && playerController.IsInBoat;
                bool unlocked = playerController != null && !playerController.IsCursorLocked;
                if (inBoat)
                {
                    controlsHintText.text = "BOAT CONTROLS — W/S Throttle/Reverse  |  A/D Steer  |  Space/Shift Coast  |  E Disembark  |  P/Esc Pause";
                }
                else
                {
                    SurvivalSwordController sword = playerController != null ? playerController.GetComponentInChildren<SurvivalSwordController>(true) : null;
                    string styleTag = sword != null && sword.HasSword ? $"{sword.StyleDisplayLabel} [Q]  |  " : "";
                    controlsHintText.text = unlocked
                        ? $"Mouse Unlocked — Click to look  |  {styleTag}LMB Slash  |  RMB Power Thrust  |  G Throw  |  E Boat/NPC  |  P/Esc Pause"
                        : $"{styleTag}LMB Slash  |  RMB Power  |  G Throw  |  H Heal / K Eat  |  T Light  |  E Boat/NPC/Fish/Smelt";
                }
            }

            if (healthSlider != null && playerHealth != null)
            {
                healthSlider.value = Mathf.Lerp(healthSlider.value, playerHealth.Health01, Time.unscaledDeltaTime * 12f);
                if (healthLabel != null)
                {
                    int medkits = inventory != null ? inventory.GetCount(ItemId.Medkit) : 0;
                    bool hasFood = inventory != null && (inventory.HasItem(ItemId.CookedFish) || inventory.HasItem(ItemId.CookedMeat) || inventory.HasItem(ItemId.Mango));
                    bool warming = playerController != null && playerHealth.Health01 < 0.99f &&
                                   CampfireInteractable.IsPointNearLitFire(playerController.transform.position, 4.6f);
                    string healCue = warming
                        ? "  (+Warmth Healing)"
                        : (medkits > 0 && playerHealth.Health01 < 0.99f
                            ? "  [H] Heal"
                            : (hasFood && playerHealth.Health01 < 0.99f ? "  [K] Eat" : string.Empty));
                    healthLabel.text = $"HP {Mathf.CeilToInt(playerHealth.CurrentHealth)}/{Mathf.RoundToInt(playerHealth.MaxHealth)}{healCue}";
                }
            }

            if (staminaSlider != null && playerController != null)
            {
                staminaSlider.value = Mathf.Lerp(staminaSlider.value, playerController.Stamina01, Time.unscaledDeltaTime * 14f);
            }

            if (damageFlashImage != null && playerHealth != null)
            {
                float lowHpPulse = playerHealth.Health01 < 0.35f && !playerHealth.IsDead
                    ? (0.14f + 0.10f * Mathf.Sin(Time.unscaledTime * 6.5f))
                    : 0f;
                float alpha = Mathf.Max(playerHealth.DamageFlashAlpha * 0.48f, lowHpPulse);
                damageFlashImage.enabled = alpha > 0.01f;
                Color c = damageFlashImage.color;
                c.a = alpha;
                damageFlashImage.color = c;
            }

            if (hitmarkerImage != null && hitmarkerTimer > 0f)
            {
                hitmarkerTimer -= Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(hitmarkerTimer / 0.16f);
                Color hc = hitmarkerBaseColor;
                hc.a = t * 0.92f;
                hitmarkerImage.color = hc;
                hitmarkerImage.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.0f, 1.55f, t);
                if (hitmarkerTimer <= 0f)
                {
                    hitmarkerImage.enabled = false;
                }
            }

            if (oxygenSlider != null)
            {
                float ox = HazardZone.CurrentOxygen01;
                bool showOx = HazardZone.IsSubmerged || ox < 0.99f;
                oxygenSlider.gameObject.SetActive(showOx);
                oxygenSlider.value = Mathf.Lerp(oxygenSlider.value, ox, Time.unscaledDeltaTime * 12f);
                if (oxygenLabel != null)
                {
                    oxygenLabel.gameObject.SetActive(showOx);
                    oxygenLabel.text = HazardZone.IsSubmerged
                        ? $"HOLDING BREATH: {Mathf.RoundToInt(ox * 100f)}% (Swim up [Space]!)"
                        : $"Recovering Breath: {Mathf.RoundToInt(ox * 100f)}%";
                }

                if (underwaterTint != null)
                {
                    underwaterTint.SetActive(HazardZone.IsSubmerged);
                }
            }

            if (signalSlider != null && radioStation != null)
            {
                signalSlider.value = Mathf.Lerp(signalSlider.value, radioStation.SignalProgress, Time.unscaledDeltaTime * 10f);
                bool show = radioStation.SignalProgress > 0.001f || (GameStateManager.Instance != null
                    && GameStateManager.Instance.CurrentState == GameState.SignalTransmitting);
                signalSlider.gameObject.SetActive(show);
                if (signalLabel != null)
                {
                    signalLabel.gameObject.SetActive(show);
                    signalLabel.text = $"Transmitting Rescue Signal... {Mathf.RoundToInt(radioStation.SignalProgress * 100f)}%";
                }
            }

            UpdatePanelFades();
        }

        private void UpdatePanelFades()
        {
            GameState state = gameStateManager != null ? gameStateManager.CurrentState : GameState.Exploring;
            float dt = Time.unscaledDeltaTime * 7.5f;
            pauseAlpha = Mathf.MoveTowards(pauseAlpha, state == GameState.Paused ? 1f : 0f, dt);
            victoryAlpha = Mathf.MoveTowards(victoryAlpha, state == GameState.Victory ? 1f : 0f, dt);
            gameOverAlpha = Mathf.MoveTowards(gameOverAlpha, state == GameState.GameOver ? 1f : 0f, dt);

            ApplyGroup(pausePanel, pauseGroup, pauseAlpha);
            ApplyGroup(victoryPanel, victoryGroup, victoryAlpha);
            ApplyGroup(gameOverPanel, gameOverGroup, gameOverAlpha);
        }

        private static void ApplyGroup(GameObject panel, CanvasGroup group, float alpha)
        {
            if (panel == null) return;
            bool visible = alpha > 0.01f;
            if (panel.activeSelf != visible)
            {
                panel.SetActive(visible);
            }

            if (group != null)
            {
                group.alpha = alpha;
                group.interactable = alpha > 0.85f;
                group.blocksRaycasts = alpha > 0.05f;
            }
        }

        public void BindRuntime(
            ObjectiveTracker tracker,
            PlayerInteractor interactor,
            InventorySystem inv,
            MilitaryRadioStation radio,
            GameStateManager gsm,
            GeneratorStation generator = null,
            PowerCableNetwork network = null,
            GameObject pauseRoot = null,
            Button resumeBtn = null,
            Button pauseRestartBtn = null,
            Text hintText = null,
            Slider oxSlider = null,
            Text oxLabel = null,
            GameObject waterTint = null)
        {
            UnhookEvents();
            objectiveTracker = tracker;
            playerInteractor = interactor;
            inventory = inv;
            radioStation = radio;
            gameStateManager = gsm;
            generatorStation = generator;
            powerNetwork = network;
            if (pauseRoot != null) pausePanel = pauseRoot;
            if (resumeBtn != null) pauseResumeButton = resumeBtn;
            if (pauseRestartBtn != null) pauseRestartButton = pauseRestartBtn;
            if (hintText != null) controlsHintText = hintText;
            if (oxSlider != null) oxygenSlider = oxSlider;
            if (oxLabel != null) oxygenLabel = oxLabel;
            if (waterTint != null) underwaterTint = waterTint;
            AutoWire();
            EnsurePanelGroups();
            HookEvents();
        }

        private void AutoWire()
        {
            if (objectiveTracker == null) objectiveTracker = FindAnyObjectByType<ObjectiveTracker>();
            if (playerInteractor == null) playerInteractor = FindAnyObjectByType<PlayerInteractor>();
            if (inventory == null) inventory = FindAnyObjectByType<InventorySystem>();
            if (radioStation == null) radioStation = FindAnyObjectByType<MilitaryRadioStation>();
            if (generatorStation == null) generatorStation = FindAnyObjectByType<GeneratorStation>();
            if (powerNetwork == null) powerNetwork = FindAnyObjectByType<PowerCableNetwork>();
            if (gameStateManager == null) gameStateManager = FindAnyObjectByType<GameStateManager>();
            if (playerController == null) playerController = FindAnyObjectByType<FirstPersonPlayerController>();
            if (playerHealth == null) playerHealth = FindAnyObjectByType<PlayerHealth>();

            if (Application.isPlaying)
            {
                MiniGameOverlayController.EnsureOnCanvas(transform);
                EnsureRuntimeVitalsFallback();
                EnsureToastWidget();
            }
        }

        private void EnsureToastWidget()
        {
            if (toastText != null || gameplayHudRoot == null) return;

            Font font = objectiveText != null ? objectiveText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject toastBg = new GameObject("ToastBackground");
            toastBg.transform.SetParent(gameplayHudRoot.transform, false);
            RectTransform rt = toastBg.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.18f, 0.72f);
            rt.anchorMax = new Vector2(0.82f, 0.80f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = toastBg.AddComponent<Image>();
            img.color = new Color(0.05f, 0.09f, 0.12f, 0.82f);
            img.raycastTarget = false;

            GameObject toastGo = new GameObject("ToastText");
            toastGo.transform.SetParent(toastBg.transform, false);
            RectTransform tRt = toastGo.AddComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(12f, 4f);
            tRt.offsetMax = new Vector2(-12f, -4f);
            toastText = toastGo.AddComponent<Text>();
            toastText.font = font;
            toastText.fontSize = 22;
            toastText.fontStyle = FontStyle.Bold;
            toastText.alignment = TextAnchor.MiddleCenter;
            toastText.color = new Color(1f, 0.93f, 0.62f);
            toastText.raycastTarget = false;
            toastBg.SetActive(false);
        }

        private void EnsurePanelGroups()
        {
            pauseGroup = EnsureGroup(pausePanel);
            victoryGroup = EnsureGroup(victoryPanel);
            gameOverGroup = EnsureGroup(gameOverPanel);
        }

        private static CanvasGroup EnsureGroup(GameObject panel)
        {
            if (panel == null) return null;
            CanvasGroup cg = panel.GetComponent<CanvasGroup>();
            if (cg == null) cg = panel.AddComponent<CanvasGroup>();
            return cg;
        }

        private void EnsureRuntimeVitalsFallback()
        {
            if (gameplayHudRoot == null || healthSlider != null)
            {
                return;
            }

            Font font = objectiveText != null ? objectiveText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject vitalsBg = new GameObject("VitalsCard");
            vitalsBg.transform.SetParent(gameplayHudRoot.transform, false);
            RectTransform vRt = vitalsBg.AddComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0.76f, 0.87f);
            vRt.anchorMax = new Vector2(0.98f, 0.97f);
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = Vector2.zero;
            Image vImg = vitalsBg.AddComponent<Image>();
            vImg.color = new Color(0.05f, 0.08f, 0.12f, 0.76f);
            vImg.raycastTarget = false;

            GameObject lblGo = new GameObject("HealthLabel");
            lblGo.transform.SetParent(vitalsBg.transform, false);
            RectTransform lRt = lblGo.AddComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.04f, 0.56f);
            lRt.anchorMax = new Vector2(0.96f, 0.96f);
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;
            healthLabel = lblGo.AddComponent<Text>();
            healthLabel.font = font;
            healthLabel.fontSize = 17;
            healthLabel.fontStyle = FontStyle.Bold;
            healthLabel.alignment = TextAnchor.MiddleLeft;
            healthLabel.color = new Color(0.98f, 0.86f, 0.86f);
            healthLabel.raycastTarget = false;

            healthSlider = CreateRuntimeBar(vitalsBg.transform, "HealthBar", new Vector2(0.04f, 0.34f), new Vector2(0.96f, 0.56f),
                new Color(0.14f, 0.06f, 0.06f, 0.95f), new Color(0.86f, 0.22f, 0.22f, 1f));
            staminaSlider = CreateRuntimeBar(vitalsBg.transform, "StaminaBar", new Vector2(0.04f, 0.10f), new Vector2(0.96f, 0.24f),
                new Color(0.08f, 0.12f, 0.16f, 0.95f), new Color(0.96f, 0.78f, 0.24f, 1f));
        }

        private static Slider CreateRuntimeBar(Transform parent, string name, Vector2 min, Vector2 max, Color bgCol, Color fillCol)
        {
            GameObject bar = new GameObject(name);
            bar.transform.SetParent(parent, false);
            RectTransform bRt = bar.AddComponent<RectTransform>();
            bRt.anchorMin = min;
            bRt.anchorMax = max;
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
            Image bImg = bar.AddComponent<Image>();
            bImg.color = bgCol;
            bImg.raycastTarget = false;

            Slider s = bar.AddComponent<Slider>();
            s.minValue = 0f;
            s.maxValue = 1f;
            s.value = 1f;
            s.interactable = false;

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(bar.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0.01f, 0.12f);
            faRt.anchorMax = new Vector2(0.99f, 0.88f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            Image fImg = fill.AddComponent<Image>();
            fImg.color = fillCol;
            fImg.raycastTarget = false;
            s.fillRect = fRt;
            return s;
        }

        private void HookEvents()
        {
            if (gameStateManager != null)
            {
                gameStateManager.OnStateChanged += HandleStateChanged;
            }

            if (pauseResumeButton != null)
            {
                pauseResumeButton.onClick.RemoveListener(Resume);
                pauseResumeButton.onClick.AddListener(Resume);
            }

            if (pauseRestartButton != null)
            {
                pauseRestartButton.onClick.RemoveListener(Restart);
                pauseRestartButton.onClick.AddListener(Restart);
            }

            if (victoryReplayButton != null)
            {
                victoryReplayButton.onClick.RemoveListener(Restart);
                victoryReplayButton.onClick.AddListener(Restart);
            }

            if (gameOverRetryButton != null)
            {
                gameOverRetryButton.onClick.RemoveListener(Restart);
                gameOverRetryButton.onClick.AddListener(Restart);
            }
        }

        private void UnhookEvents()
        {
            if (gameStateManager != null)
            {
                gameStateManager.OnStateChanged -= HandleStateChanged;
            }
        }

        private void HandleStateChanged(GameState previous, GameState next)
        {
            if (next == GameState.Victory || next == GameState.GameOver)
            {
                RefreshEndScreenStats();
            }

            RefreshStaticVisibility(next);
        }

        public void TriggerHitmarker(bool isKill = false)
        {
            EnsureHitmarkerWidget();
            if (hitmarkerImage == null) return;

            hitmarkerTimer = 0.16f;
            hitmarkerBaseColor = isKill ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 0.94f, 0.72f);
            hitmarkerImage.enabled = true;
            hitmarkerImage.color = hitmarkerBaseColor;
        }

        private void EnsureHitmarkerWidget()
        {
            if (hitmarkerImage != null || gameplayHudRoot == null) return;

            GameObject go = new GameObject("CrosshairHitmarker");
            go.transform.SetParent(gameplayHudRoot.transform, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(18f, 18f);
            rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            hitmarkerImage = go.AddComponent<Image>();
            hitmarkerImage.color = Color.white;
            hitmarkerImage.raycastTarget = false;
            hitmarkerImage.enabled = false;
        }

        public void RefreshEndScreenStats()
        {
            if (victoryStatsText != null && objectiveTracker != null)
            {
                victoryStatsText.text = objectiveTracker.BuildRunStatsSummary(inventory);
            }
        }

        private void RefreshStaticVisibility(GameState state)
        {
            bool gameplay = state == GameState.Exploring || state == GameState.SignalTransmitting || state == GameState.MiniGame;
            if (gameplayHudRoot != null)
            {
                gameplayHudRoot.SetActive(gameplay || state == GameState.Paused);
            }

            // Soft fades are driven in UpdatePanelFades; keep active state in sync for first frame.
            if (state == GameState.Paused)
            {
                pauseAlpha = Mathf.Max(pauseAlpha, 0.05f);
                if (pausePanel != null) pausePanel.transform.SetAsLastSibling();
            }

            if (state == GameState.Victory)
            {
                victoryAlpha = Mathf.Max(victoryAlpha, 0.05f);
                MiniGameOverlayController.Instance?.ForceClose(silent: true);
                if (victoryPanel != null) victoryPanel.transform.SetAsLastSibling();
            }

            if (state == GameState.GameOver)
            {
                gameOverAlpha = Mathf.Max(gameOverAlpha, 0.05f);
                MiniGameOverlayController.Instance?.ForceClose(silent: true);
                if (gameOverPanel != null) gameOverPanel.transform.SetAsLastSibling();
            }
        }

        private void Resume()
        {
            if (gameStateManager != null && gameStateManager.IsPaused)
            {
                gameStateManager.TogglePause();
            }
        }

        private void Restart()
        {
            // Always clear the mini-game raycast blocker before scene reload so Replay is clickable
            MiniGameOverlayController.Instance?.ForceClose(silent: true);
            pauseAlpha = victoryAlpha = gameOverAlpha = 0f;

            if (gameStateManager != null)
            {
                gameStateManager.RestartGame();
            }
            else
            {
                Time.timeScale = 1f;
                UnityEngine.SceneManagement.SceneManager.LoadScene(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            }
        }
    }
}
