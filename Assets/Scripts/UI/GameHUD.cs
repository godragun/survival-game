using UnityEngine;
using UnityEngine.UI;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Full offline HUD: objective card, prompt, parts/cable/safety bar, signal progress,
    /// Pause panel (P), Victory panel (Replay), and GameOver panel (Retry).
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
                chapterText.text = objectiveTracker.CurrentChapterTitle;
            }

            if (objectiveText != null && objectiveTracker != null)
            {
                objectiveText.text = objectiveTracker.CurrentObjective;
            }

            if (promptText != null)
            {
                string prompt = playerInteractor != null ? playerInteractor.CurrentPrompt : string.Empty;
                promptText.text = prompt;
                promptText.enabled = !string.IsNullOrEmpty(prompt);
                if (promptText.transform.parent != null && promptText.transform.parent.name == "PromptBackground")
                {
                    promptText.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(prompt));
                }
            }

            if (inventoryText != null && objectiveTracker != null)
            {
                inventoryText.text = objectiveTracker.BuildInventorySummary(inventory, generatorStation, powerNetwork);
            }

            if (controlsHintText != null)
            {
                bool unlocked = playerController != null && !playerController.IsCursorLocked;
                controlsHintText.text = unlocked
                    ? "Mouse Unlocked — Click to look  |  WASD Move  |  Click Sword  |  G Throw  |  H Heal  |  E Interact  |  P Pause"
                    : "WASD Move  |  Shift Sprint  |  Space Jump/Swim  |  Click Sword  |  G Throw  |  H Heal  |  E Interact  |  P Pause";
            }

            if (healthSlider != null && playerHealth != null)
            {
                healthSlider.value = playerHealth.Health01;
                if (healthLabel != null)
                {
                    int medkits = inventory != null ? inventory.GetCount(ItemId.Medkit) : 0;
                    string healCue = medkits > 0 && playerHealth.Health01 < 0.99f ? "  [H] Heal" : string.Empty;
                    healthLabel.text = $"HP {Mathf.CeilToInt(playerHealth.CurrentHealth)}/{Mathf.RoundToInt(playerHealth.MaxHealth)}{healCue}";
                }
            }

            if (staminaSlider != null && playerController != null)
            {
                staminaSlider.value = playerController.Stamina01;
            }

            if (damageFlashImage != null && playerHealth != null)
            {
                float alpha = playerHealth.DamageFlashAlpha;
                damageFlashImage.enabled = alpha > 0.01f;
                Color c = damageFlashImage.color;
                c.a = alpha * 0.48f;
                damageFlashImage.color = c;
            }

            if (oxygenSlider != null)
            {
                float ox = HazardZone.CurrentOxygen01;
                bool showOx = HazardZone.IsSubmerged || ox < 0.99f;
                oxygenSlider.gameObject.SetActive(showOx);
                oxygenSlider.value = ox;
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
                signalSlider.value = radioStation.SignalProgress;
                bool show = radioStation.SignalProgress > 0.001f || (GameStateManager.Instance != null
                    && GameStateManager.Instance.CurrentState == GameState.SignalTransmitting);
                signalSlider.gameObject.SetActive(show);
                if (signalLabel != null)
                {
                    signalLabel.gameObject.SetActive(show);
                    signalLabel.text = $"Transmitting Rescue Signal... {Mathf.RoundToInt(radioStation.SignalProgress * 100f)}%";
                }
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

        public void RefreshEndScreenStats()
        {
            if (victoryStatsText != null && objectiveTracker != null)
            {
                victoryStatsText.text = objectiveTracker.BuildRunStatsSummary(inventory);
            }
        }

        private void RefreshStaticVisibility(GameState state)
        {
            bool gameplay = state == GameState.Exploring || state == GameState.SignalTransmitting;
            if (gameplayHudRoot != null)
            {
                gameplayHudRoot.SetActive(gameplay);
            }

            if (pausePanel != null)
            {
                pausePanel.SetActive(state == GameState.Paused);
            }

            if (victoryPanel != null)
            {
                victoryPanel.SetActive(state == GameState.Victory);
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(state == GameState.GameOver);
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
            if (gameStateManager != null)
            {
                gameStateManager.RestartGame();
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            }
        }
    }
}
