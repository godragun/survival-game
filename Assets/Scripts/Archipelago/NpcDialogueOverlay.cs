using System;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Interactive branching NPC conversation panel integrated with GameStateManager.MiniGame
    /// and voiced NPC audio lines.
    /// </summary>
    public class NpcDialogueOverlay : MonoBehaviour
    {
        public static NpcDialogueOverlay Instance { get; private set; }

        private GameObject backdrop;
        private Text speakerText;
        private Text lineText;
        private Button primaryBtn;
        private Text primaryLabel;
        private Button secondaryBtn;
        private Text secondaryLabel;

        private Action primaryAction;
        private Action secondaryAction;
        private Vector3 speakerPos;
        private bool isOpen;
        private bool uiBuilt;

        public bool IsOpen => isOpen;

        public static NpcDialogueOverlay EnsureOnCanvas()
        {
            if (Instance != null)
            {
                Instance.EnsureBuilt();
                return Instance;
            }

            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return null;

            NpcDialogueOverlay existing = canvas.GetComponent<NpcDialogueOverlay>() ?? canvas.gameObject.AddComponent<NpcDialogueOverlay>();
            Instance = existing;
            existing.EnsureBuilt();
            existing.Close(silent: true);
            return existing;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!isOpen) return;
            bool esc = Input.GetKeyDown(KeyCode.Escape);
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) esc = true;
#endif
            if (esc) Close(silent: false);
        }

        public void OpenConversation(
            string speakerTitle,
            string speechLine,
            Vector3 worldPos,
            string primaryButtonText,
            Action onPrimary,
            string secondaryButtonText,
            Action onSecondary)
        {
            if (GameStateManager.Instance != null &&
                (GameStateManager.Instance.CurrentState == GameState.Victory ||
                 GameStateManager.Instance.CurrentState == GameState.GameOver))
            {
                return;
            }

            EnsureBuilt();
            isOpen = true;
            speakerPos = worldPos;
            primaryAction = onPrimary;
            secondaryAction = onSecondary;

            if (speakerText != null) speakerText.text = speakerTitle.ToUpperInvariant();
            if (lineText != null) lineText.text = speechLine;

            if (primaryBtn != null)
            {
                bool showP = !string.IsNullOrEmpty(primaryButtonText) && onPrimary != null;
                primaryBtn.gameObject.SetActive(showP);
                if (primaryLabel != null && showP) primaryLabel.text = primaryButtonText;
            }

            if (secondaryBtn != null)
            {
                bool showS = !string.IsNullOrEmpty(secondaryButtonText) && onSecondary != null;
                secondaryBtn.gameObject.SetActive(showS);
                if (secondaryLabel != null && showS) secondaryLabel.text = secondaryButtonText;
            }

            backdrop.SetActive(true);
            backdrop.transform.SetAsLastSibling();
            GameStateManager.Instance?.EnterMiniGame();
            VoiceAndEffortAudio.PlayNpcGreeting(worldPos);
        }

        public void UpdateSpeech(string newLine)
        {
            if (lineText != null) lineText.text = newLine;
        }

        public void Close(bool silent)
        {
            bool wasOpen = isOpen || (backdrop != null && backdrop.activeSelf);
            isOpen = false;
            if (backdrop != null) backdrop.SetActive(false);
            if (!wasOpen) return;

            if (!silent)
            {
                VoiceAndEffortAudio.PlayNpcFarewell(speakerPos);
            }
            if (GameStateManager.Instance != null && GameStateManager.Instance.IsInMiniGame)
            {
                GameStateManager.Instance.ExitMiniGame(GameState.Exploring);
            }
        }

        private void EnsureBuilt()
        {
            if (uiBuilt && backdrop != null) return;
            Canvas canvas = GetComponent<Canvas>() ?? GetComponentInParent<Canvas>() ?? FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            backdrop = CreatePanel(canvas.transform, "NpcDialogueBackdrop", Vector2.zero, Vector2.one, new Color(0.01f, 0.03f, 0.06f, 0.62f));
            GameObject box = CreatePanel(backdrop.transform, "DialogueBox", new Vector2(0.18f, 0.14f), new Vector2(0.82f, 0.50f), new Color(0.06f, 0.09f, 0.14f, 0.96f));

            speakerText = CreateText(box.transform, "Speaker", "SURVIVOR NPC", font, 22, FontStyle.Bold, new Color(1f, 0.88f, 0.38f), new Vector2(0.04f, 0.78f), new Vector2(0.84f, 0.96f));
            lineText = CreateText(box.transform, "SpeechLine", "", font, 18, FontStyle.Normal, new Color(0.92f, 0.96f, 1f), new Vector2(0.04f, 0.30f), new Vector2(0.96f, 0.78f));
            lineText.alignment = TextAnchor.UpperLeft;

            primaryBtn = CreateButton(box.transform, "PrimaryBtn", "Accept Contract", font, new Vector2(0.04f, 0.06f), new Vector2(0.42f, 0.24f), new Color(0.18f, 0.54f, 0.34f), out primaryLabel, () => primaryAction?.Invoke());
            secondaryBtn = CreateButton(box.transform, "SecondaryBtn", "Island Tips", font, new Vector2(0.44f, 0.06f), new Vector2(0.74f, 0.24f), new Color(0.22f, 0.38f, 0.58f), out secondaryLabel, () => secondaryAction?.Invoke());
            CreateButton(box.transform, "LeaveBtn", "Goodbye [Esc]", font, new Vector2(0.76f, 0.06f), new Vector2(0.96f, 0.24f), new Color(0.50f, 0.22f, 0.22f), out _, () => Close(false));

            backdrop.SetActive(false);
            uiBuilt = true;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static Text CreateText(Transform parent, string name, string body, Font font, int size, FontStyle style, Color color, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Text txt = go.AddComponent<Text>();
            txt.text = body;
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleLeft;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Font font, Vector2 min, Vector2 max, Color bgColor, out Text labelRef, Action onClick)
        {
            GameObject go = CreatePanel(parent, name, min, max, bgColor);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            labelRef = CreateText(go.transform, "Label", label, font, 16, FontStyle.Bold, Color.white, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));
            labelRef.alignment = TextAnchor.MiddleCenter;
            return btn;
        }
    }
}
