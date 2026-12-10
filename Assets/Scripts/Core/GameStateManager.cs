using System;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Tracks the current game state, raises change events, and handles offline restart.
    /// Place one instance in your main gameplay scene (or on a DontDestroyOnLoad bootstrap object).
    /// </summary>
    public class GameStateManager : MonoBehaviour
    {
        public static GameStateManager Instance { get; private set; }

        [Header("State")]
        [SerializeField] private GameState startingState = GameState.Exploring;
        [SerializeField] private GameState currentState = GameState.Exploring;

        [Header("Restart")]
        [Tooltip("Leave empty to reload the currently active scene.")]
        [SerializeField] private string gameplaySceneName = "";

        [Header("Cursor")]
        [SerializeField] private bool lockCursorWhileExploring = true;

        /// <summary>Fired whenever the game state changes. Args: previous, next.</summary>
        public event Action<GameState, GameState> OnStateChanged;

        public GameState CurrentState => currentState;
        public bool IsExploring => currentState == GameState.Exploring;
        public bool IsPaused => currentState == GameState.Paused;
        public bool IsInMiniGame => currentState == GameState.MiniGame;
        public bool IsGameplayInputAllowed =>
            currentState == GameState.Exploring || currentState == GameState.SignalTransmitting;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[GameStateManager] Duplicate instance destroyed.");
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Time.timeScale = 1f;
            currentState = startingState;
            if (currentState == GameState.Paused)
            {
                currentState = GameState.Exploring;
            }

            ApplyCursorForState(currentState);
        }

        private void Update()
        {
            bool pressedP = Input.GetKeyDown(KeyCode.P);
            bool pressedEsc = Input.GetKeyDown(KeyCode.Escape);
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.pKey.wasPressedThisFrame) pressedP = true;
                if (Keyboard.current.escapeKey.wasPressedThisFrame) pressedEsc = true;
            }
#endif
            // P or Esc toggles pause while exploring/transmitting; Esc also resumes from Pause.
            // Mini-game Esc is owned by the active overlay, but if no overlay is open, recover safely!
            if (currentState == GameState.MiniGame)
            {
                bool anyOverlayOpen =
                    (NpcDialogueOverlay.Instance != null && NpcDialogueOverlay.Instance.IsOpen) ||
                    (TraderShopOverlay.Instance != null && TraderShopOverlay.Instance.IsOpen) ||
                    (WeaponCraftingOverlay.Instance != null && WeaponCraftingOverlay.Instance.IsOpen) ||
                    (MiniGameOverlayController.Instance != null && MiniGameOverlayController.Instance.IsOpen);
                if (!anyOverlayOpen)
                {
                    ExitMiniGame(GameState.Exploring);
                }
                return;
            }

            if (currentState == GameState.Victory ||
                currentState == GameState.GameOver ||
                currentState == GameState.Cinematic)
            {
                return;
            }

            // Guard against stuck timeScale after hitstop or menu close
            if ((currentState == GameState.Exploring || currentState == GameState.SignalTransmitting) &&
                hitstopCoroutine == null && Time.timeScale < 0.99f)
            {
                Time.timeScale = 1f;
            }

            if (pressedP || pressedEsc)
            {
                TogglePause();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Safely changes state and notifies listeners. No-ops if already in that state.
        /// </summary>
        public void SetState(GameState newState)
        {
            if (currentState == newState)
            {
                return;
            }

            GameState previous = currentState;
            currentState = newState;
            ApplyCursorForState(currentState);

            OnStateChanged?.Invoke(previous, currentState);
            Debug.Log($"[GameStateManager] {previous} -> {currentState}");
        }

        public void TogglePause()
        {
            if (currentState == GameState.Victory || currentState == GameState.GameOver)
            {
                return;
            }

            if (currentState == GameState.Paused)
            {
                SetState(GameState.Exploring);
                Time.timeScale = 1f;
            }
            else
            {
                SetState(GameState.Paused);
                Time.timeScale = 0f;
            }
        }

        private Coroutine hitstopCoroutine;

        public void TriggerHitstop(float realtimeSeconds = 0.032f, float scaleDuringHit = 0.14f)
        {
            if (currentState != GameState.Exploring && currentState != GameState.SignalTransmitting)
            {
                return;
            }

            if (hitstopCoroutine != null)
            {
                StopCoroutine(hitstopCoroutine);
            }

            hitstopCoroutine = StartCoroutine(HitstopRoutine(Mathf.Clamp(realtimeSeconds, 0.015f, 0.06f), Mathf.Clamp(scaleDuringHit, 0.05f, 0.5f)));
        }

        private System.Collections.IEnumerator HitstopRoutine(float seconds, float scale)
        {
            Time.timeScale = scale;
            yield return new WaitForSecondsRealtime(seconds);
            if (currentState == GameState.Exploring || currentState == GameState.SignalTransmitting)
            {
                Time.timeScale = 1f;
            }

            hitstopCoroutine = null;
        }

        public void BeginSignalTransmission()
        {
            if (currentState == GameState.Victory || currentState == GameState.GameOver)
            {
                return;
            }

            Time.timeScale = 1f;
            SetState(GameState.SignalTransmitting);
        }

        public void EnterMiniGame()
        {
            if (currentState == GameState.Victory || currentState == GameState.GameOver || currentState == GameState.Paused)
            {
                return;
            }

            Time.timeScale = 1f;
            SetState(GameState.MiniGame);
        }

        public void ExitMiniGame(GameState returnState = GameState.Exploring)
        {
            if (currentState != GameState.MiniGame)
            {
                return;
            }

            Time.timeScale = 1f;
            SetState(returnState);
        }

        public void EnterCinematic()
        {
            if (currentState == GameState.GameOver) return;
            Time.timeScale = 1f;
            MiniGameOverlayController.Instance?.ForceClose(silent: true);
            SetState(GameState.Cinematic);
        }

        public void ExitCinematic(GameState nextState = GameState.Exploring)
        {
            if (currentState != GameState.Cinematic) return;
            Time.timeScale = 1f;
            SetState(nextState);
        }

        public void TriggerVictory()
        {
            Time.timeScale = 1f;
            MiniGameOverlayController.Instance?.ForceClose(silent: true);
            SetState(GameState.Victory);
        }

        public void TriggerGameOver()
        {
            Time.timeScale = 1f;
            MiniGameOverlayController.Instance?.ForceClose(silent: true);
            SetState(GameState.GameOver);
        }

        public void RetryFromCheckpoint()
        {
            Time.timeScale = 1f;
            MiniGameOverlayController.Instance?.ForceClose(silent: true);
            AirplaneCrashDirector.SkipCrashOnNextReload = true;

            FirstPersonPlayerController pc = FindAnyObjectByType<FirstPersonPlayerController>();
            PlayerHealth hp = pc != null ? pc.GetComponent<PlayerHealth>() : FindAnyObjectByType<PlayerHealth>();
            if (hp != null)
            {
                hp.SetHealth(hp.MaxHealth);
            }

            if (pc != null)
            {
                if (pc.IsInHorse && pc.MountedHorse != null) pc.MountedHorse.DismountRider();
                if (pc.IsInBoat) pc.SetBoatRiding(false);

                Vector3 targetPos = pc.LastSafePosition;
                if (DungeonLevelManager.Instance != null && DungeonLevelManager.Instance.IsPlayerInsideDungeon)
                {
                    GameObject f1 = GameObject.Find("F1_EntrySpawnPoint");
                    if (f1 != null) targetPos = f1.transform.position;
                }
                else if (targetPos.y < 0.35f)
                {
                    GameObject rsp = GameObject.Find("RespawnPoint");
                    targetPos = rsp != null ? rsp.transform.position : new Vector3(-30f, 2.2f, -2f);
                }

                CharacterController cc = pc.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                pc.transform.position = targetPos + Vector3.up * 0.25f;
                if (cc != null) cc.enabled = true;

                SurvivalSwordController sword = pc.GetComponentInChildren<SurvivalSwordController>(true);
                sword?.SetSuppressedByRifle(false);
            }

            SetState(GameState.Exploring);
            ApplyCursorForState(GameState.Exploring);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Respawned at last safe checkpoint — progress preserved!", 2.5f);
        }

        /// <summary>
        /// Fully offline restart: reloads the gameplay scene and resets time scale without re-running the crash intro.
        /// Wire this to a Replay / Full Reset UI button.
        /// </summary>
        public void RestartGame()
        {
            Time.timeScale = 1f;
            MiniGameOverlayController.Instance?.ForceClose(silent: true);
            AirplaneCrashDirector.SkipCrashOnNextReload = true;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            OnStateChanged = null;

            string sceneToLoad = string.IsNullOrWhiteSpace(gameplaySceneName)
                ? SceneManager.GetActiveScene().name
                : gameplaySceneName;

            SceneManager.LoadScene(sceneToLoad);
        }

        private void ApplyCursorForState(GameState state)
        {
            bool showCursor = state == GameState.Paused
                              || state == GameState.MiniGame
                              || state == GameState.Victory
                              || state == GameState.GameOver
                              || !lockCursorWhileExploring;

            Cursor.visible = showCursor;
            Cursor.lockState = showCursor ? CursorLockMode.None : CursorLockMode.Locked;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (startingState == GameState.Paused)
            {
                Debug.LogWarning("[GameStateManager] Starting in Paused is unusual for play mode.");
            }
        }
#endif
    }
}
