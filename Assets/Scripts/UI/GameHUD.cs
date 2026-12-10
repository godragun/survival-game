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

        private GameObject chapterBannerRoot;
        private CanvasGroup chapterBannerGroup;
        private Text chapterBannerTitle;
        private Text chapterBannerSub;
        private float chapterBannerTimer;
        private Text tacticalStatusText;
        private GameObject dragonBossPanel;
        private Text dragonBossTitle;
        private Slider dragonBossSlider;
        private Text dragonBossPhase;
        private DayNightCycle cachedDayNight;
        private SurvivalSwordController cachedSword;
        private float nextSlowHudRefreshTime;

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
            if (gameplayHudRoot != null) CornerMinimapHUD.EnsureAttached(gameplayHudRoot.transform);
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
            if (Time.unscaledTime >= nextSlowHudRefreshTime)
            {
                nextSlowHudRefreshTime = Time.unscaledTime + 0.22f;
                if (cachedDayNight == null) cachedDayNight = FindAnyObjectByType<DayNightCycle>();
                if (cachedSword == null && playerController != null)
                {
                    cachedSword = playerController.GetComponentInChildren<SurvivalSwordController>(true);
                }

                if (chapterText != null && objectiveTracker != null)
                {
                    Transform playerTf = playerController != null ? playerController.transform : null;
                    string nav = objectiveTracker.BuildNavigationHint(playerTf, inventory, generatorStation, powerNetwork, radioStation);
                    string clock = cachedDayNight != null ? $"   |   {cachedDayNight.PhaseLabel}" : string.Empty;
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

                if (inventoryText != null && objectiveTracker != null)
                {
                    inventoryText.text = objectiveTracker.BuildInventorySummary(inventory, generatorStation, powerNetwork);
                }

                if (controlsHintText != null)
                {
                    bool inBoat = playerController != null && playerController.IsInBoat;
                    bool inHorse = playerController != null && playerController.IsInHorse;
                    bool unlocked = playerController != null && !playerController.IsCursorLocked;
                    if (inBoat)
                    {
                        controlsHintText.text = "BOAT — W/S Throttle/Reverse  |  A/D Steer  |  Space Boost  |  E Disembark  |  P/Esc Pause";
                    }
                    else if (inHorse)
                    {
                        WildAnimalAI h = playerController.MountedHorse;
                        int bag = h != null ? h.SaddlebagCount : 0;
                        controlsHintText.text = $"HORSE — W/S Move  |  A/D Steer  |  Shift Gallop  |  Space Jump  |  B/N Saddlebag ({bag}/24)  |  E/R Dismount";
                    }
                    else
                    {
                        string styleTag = cachedSword != null && (cachedSword.HasSword || cachedSword.HasPickaxe) ? $"{cachedSword.StyleDisplayLabel}  |  " : "";
                        controlsHintText.text = unlocked
                            ? $"Mouse Unlocked — Click to look  |  {styleTag}LMB Strike  |  RMB Power  |  E Boat/Horse/NPC  |  P/Esc Pause"
                            : $"{styleTag}LMB Strike  |  RMB Power  |  [X/4/5] Tools/Gun  |  [H] Heal/[K] Eat  |  [T] Light  |  [F5] Save";
                    }
                }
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

            UpdateChapterBanner();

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

        public void ShowChapterBanner(string title, string subtitle)
        {
            if (chapterBannerRoot == null && gameplayHudRoot != null)
            {
                Canvas canvas = GetComponentInParent<Canvas>() ?? FindAnyObjectByType<Canvas>();
                Transform parent = canvas != null ? canvas.transform : gameplayHudRoot.transform;
                chapterBannerRoot = new GameObject("ChapterIntroBanner");
                chapterBannerRoot.transform.SetParent(parent, false);
                RectTransform rt = chapterBannerRoot.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.22f, 0.54f);
                rt.anchorMax = new Vector2(0.78f, 0.68f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;

                Image bg = chapterBannerRoot.AddComponent<Image>();
                bg.color = new Color(0.05f, 0.08f, 0.12f, 0.82f);
                bg.raycastTarget = false;
                chapterBannerGroup = chapterBannerRoot.AddComponent<CanvasGroup>();
                chapterBannerGroup.blocksRaycasts = false;

                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

                GameObject tGo = new GameObject("Title");
                tGo.transform.SetParent(chapterBannerRoot.transform, false);
                RectTransform tRt = tGo.AddComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.04f, 0.45f);
                tRt.anchorMax = new Vector2(0.96f, 0.94f);
                tRt.offsetMin = tRt.offsetMax = Vector2.zero;
                chapterBannerTitle = tGo.AddComponent<Text>();
                chapterBannerTitle.font = font;
                chapterBannerTitle.fontSize = 24;
                chapterBannerTitle.fontStyle = FontStyle.Bold;
                chapterBannerTitle.color = new Color(1f, 0.84f, 0.34f);
                chapterBannerTitle.alignment = TextAnchor.MiddleCenter;
                chapterBannerTitle.raycastTarget = false;

                GameObject sGo = new GameObject("Subtitle");
                sGo.transform.SetParent(chapterBannerRoot.transform, false);
                RectTransform sRt = sGo.AddComponent<RectTransform>();
                sRt.anchorMin = new Vector2(0.05f, 0.06f);
                sRt.anchorMax = new Vector2(0.95f, 0.46f);
                sRt.offsetMin = sRt.offsetMax = Vector2.zero;
                chapterBannerSub = sGo.AddComponent<Text>();
                chapterBannerSub.font = font;
                chapterBannerSub.fontSize = 15;
                chapterBannerSub.color = new Color(0.90f, 0.95f, 1f);
                chapterBannerSub.alignment = TextAnchor.MiddleCenter;
                chapterBannerSub.raycastTarget = false;
            }

            if (chapterBannerRoot == null) return;
            if (chapterBannerTitle != null) chapterBannerTitle.text = title;
            if (chapterBannerSub != null) chapterBannerSub.text = subtitle;
            chapterBannerTimer = 4.6f;
            chapterBannerRoot.SetActive(true);
            chapterBannerRoot.transform.SetAsLastSibling();
        }

        private void UpdateChapterBanner()
        {
            if (chapterBannerRoot == null || !chapterBannerRoot.activeSelf) return;
            chapterBannerTimer -= Time.unscaledDeltaTime;
            if (chapterBannerTimer <= 0f)
            {
                chapterBannerRoot.SetActive(false);
                return;
            }

            if (chapterBannerGroup != null)
            {
                float a = chapterBannerTimer < 0.8f
                    ? Mathf.Clamp01(chapterBannerTimer / 0.8f)
                    : (chapterBannerTimer > 4.0f ? Mathf.Clamp01((4.6f - chapterBannerTimer) / 0.6f) : 1f);
                chapterBannerGroup.alpha = a;
            }
        }

        public void UpdateDragonBossBar(bool visible, string title, float hp01, string phaseLabel)
        {
            if (dragonBossPanel == null && gameplayHudRoot != null)
            {
                Font font = objectiveText != null ? objectiveText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                dragonBossPanel = new GameObject("DragonBossBarPanel");
                dragonBossPanel.transform.SetParent(gameplayHudRoot.transform, false);
                RectTransform rt = dragonBossPanel.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.28f, 0.87f);
                rt.anchorMax = new Vector2(0.72f, 0.96f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                Image bg = dragonBossPanel.AddComponent<Image>();
                bg.color = new Color(0.10f, 0.04f, 0.04f, 0.84f);
                bg.raycastTarget = false;

                GameObject tGo = new GameObject("DragonTitle");
                tGo.transform.SetParent(dragonBossPanel.transform, false);
                RectTransform tRt = tGo.AddComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.03f, 0.56f); tRt.anchorMax = new Vector2(0.60f, 0.96f); tRt.offsetMin = tRt.offsetMax = Vector2.zero;
                dragonBossTitle = tGo.AddComponent<Text>();
                dragonBossTitle.font = font; dragonBossTitle.fontSize = 15; dragonBossTitle.fontStyle = FontStyle.Bold;
                dragonBossTitle.color = new Color(1f, 0.84f, 0.36f); dragonBossTitle.alignment = TextAnchor.MiddleLeft;
                dragonBossTitle.raycastTarget = false;

                GameObject pGo = new GameObject("DragonPhase");
                pGo.transform.SetParent(dragonBossPanel.transform, false);
                RectTransform pRt = pGo.AddComponent<RectTransform>();
                pRt.anchorMin = new Vector2(0.60f, 0.56f); pRt.anchorMax = new Vector2(0.97f, 0.96f); pRt.offsetMin = pRt.offsetMax = Vector2.zero;
                dragonBossPhase = pGo.AddComponent<Text>();
                dragonBossPhase.font = font; dragonBossPhase.fontSize = 13; dragonBossPhase.fontStyle = FontStyle.Bold;
                dragonBossPhase.color = new Color(1f, 0.46f, 0.22f); dragonBossPhase.alignment = TextAnchor.MiddleRight;
                dragonBossPhase.raycastTarget = false;

                dragonBossSlider = CreateRuntimeBar(dragonBossPanel.transform, "DragonHpSlider",
                    new Vector2(0.03f, 0.14f), new Vector2(0.97f, 0.48f),
                    new Color(0.18f, 0.05f, 0.05f, 0.95f), new Color(0.92f, 0.24f, 0.14f, 1f));
            }

            if (dragonBossPanel == null) return;
            dragonBossPanel.SetActive(visible);
            if (!visible) return;
            if (dragonBossTitle != null) dragonBossTitle.text = title;
            if (dragonBossPhase != null) dragonBossPhase.text = phaseLabel;
            if (dragonBossSlider != null) dragonBossSlider.value = Mathf.Clamp01(hp01);
        }

        public void SetTacticalStatus(string text)
        {
            if (tacticalStatusText == null && gameplayHudRoot != null)
            {
                GameObject go = new GameObject("TacticalStatusPill");
                go.transform.SetParent(gameplayHudRoot.transform, false);
                RectTransform rt = go.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.66f, 0.14f);
                rt.anchorMax = new Vector2(0.98f, 0.22f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                tacticalStatusText = go.AddComponent<Text>();
                tacticalStatusText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                tacticalStatusText.fontSize = 16;
                tacticalStatusText.fontStyle = FontStyle.Bold;
                tacticalStatusText.alignment = TextAnchor.MiddleRight;
                tacticalStatusText.color = new Color(0.95f, 0.92f, 0.65f);
                tacticalStatusText.raycastTarget = false;
            }

            if (tacticalStatusText != null)
            {
                tacticalStatusText.text = text ?? string.Empty;
                tacticalStatusText.enabled = !string.IsNullOrEmpty(text);
            }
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
            // Always clear overlays & raycast blockers cleanly before resuming/reloading
            MiniGameOverlayController.Instance?.ForceClose(silent: true);
            pauseAlpha = victoryAlpha = gameOverAlpha = 0f;

            if (gameStateManager != null &&
                (gameStateManager.CurrentState == GameState.GameOver || gameStateManager.CurrentState == GameState.Paused))
            {
                if (gameOverPanel != null) gameOverPanel.SetActive(false);
                if (pausePanel != null) pausePanel.SetActive(false);
                gameStateManager.RetryFromCheckpoint();
                return;
            }

            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);

            if (gameStateManager != null)
            {
                gameStateManager.RestartGame();
            }
            else
            {
                Time.timeScale = 1f;
                AirplaneCrashDirector.SkipCrashOnNextReload = true;
                UnityEngine.SceneManagement.SceneManager.LoadScene(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            }
        }
    }
}
