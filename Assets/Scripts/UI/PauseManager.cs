using Prototype4.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Prototype4.UI
{
    public class PauseManager : MonoBehaviour
    {
        [Header("Audio References")]
        [SerializeField]
        private AudioSource backgroundMusic;

        private bool isPaused = false;

        private Canvas pauseCanvas;
        private GameObject styledPauseOverlay;

        void Start()
        {
            if (backgroundMusic == null)
            {
                GameObject audioManager = GameObject.Find("AudioManager");
                if (audioManager != null)
                {
                    backgroundMusic = audioManager.GetComponent<AudioSource>();
                }
            }

            BuildStyledPauseMenu();
            GameEvents.OnPlayerDied += OnPlayerDied;
        }

        void OnDestroy()
        {
            GameEvents.OnPlayerDied -= OnPlayerDied;
        }

        void OnPlayerDied()
        {
            if (backgroundMusic != null && backgroundMusic.isPlaying)
                backgroundMusic.Pause();
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (isPaused)
                    Resume();
                else
                    Pause();
            }
        }

        void BuildStyledPauseMenu()
        {
            GameObject canvasObj = new GameObject("PauseCanvas");
            canvasObj.transform.SetParent(transform);
            pauseCanvas = canvasObj.AddComponent<Canvas>();
            pauseCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            pauseCanvas.sortingOrder = 150;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            styledPauseOverlay = new GameObject("PauseOverlay");
            styledPauseOverlay.transform.SetParent(canvasObj.transform, false);
            RectTransform overlayRect = styledPauseOverlay.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;

            Image overlayBg = styledPauseOverlay.AddComponent<Image>();
            overlayBg.color = new Color(0, 0, 0, 0.65f);

            GameObject frame = UIHelper.CreateChild(styledPauseOverlay, "Frame");
            RectTransform frameRect = frame.AddComponent<RectTransform>();
            frameRect.anchorMin = new Vector2(0.3f, 0.2f);
            frameRect.anchorMax = new Vector2(0.7f, 0.8f);
            frameRect.offsetMin = Vector2.zero;
            frameRect.offsetMax = Vector2.zero;

            Image frameBorder = frame.AddComponent<Image>();
            frameBorder.color = UIHelper.GOLD_DIM;

            GameObject inner = UIHelper.CreateChild(frame, "Inner");
            RectTransform innerRect = inner.AddComponent<RectTransform>();
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(3, 3);
            innerRect.offsetMax = new Vector2(-3, -3);
            Image innerBg = inner.AddComponent<Image>();
            innerBg.color = UIHelper.BG_DARK;

            GameObject title = UIHelper.CreateChild(inner, "Title");
            RectTransform titleRect = title.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 0.78f);
            titleRect.anchorMax = new Vector2(1, 0.95f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            TextMeshProUGUI titleTmp = title.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "PAUSED";
            titleTmp.fontSize = 66;
            titleTmp.color = UIHelper.GOLD;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 33;
            titleTmp.fontSizeMax = 66;
            UIHelper.ApplyCrispText(titleTmp);

            BuildPauseButton(inner, "RESUME", 0.62f, 0.75f, Resume);
            BuildPauseButton(inner, "RESTART", 0.46f, 0.59f, Restart);
            BuildPauseButton(inner, "MAIN MENU", 0.30f, 0.43f, QuitToMenu);
            BuildPauseButton(inner, "QUIT GAME", 0.14f, 0.27f, QuitGame);

            GameObject hint = UIHelper.CreateChild(inner, "Hint");
            RectTransform hintRect = hint.AddComponent<RectTransform>();
            hintRect.anchorMin = new Vector2(0, 0.03f);
            hintRect.anchorMax = new Vector2(1, 0.12f);
            hintRect.offsetMin = Vector2.zero;
            hintRect.offsetMax = Vector2.zero;
            TextMeshProUGUI hintTmp = hint.AddComponent<TextMeshProUGUI>();
            hintTmp.text = "Press ESC to resume";
            hintTmp.fontSize = 22;
            hintTmp.color = new Color(0.4f, 0.38f, 0.32f, 0.7f);
            hintTmp.alignment = TextAlignmentOptions.Center;
            hintTmp.enableAutoSizing = true;
            hintTmp.fontSizeMin = 13;
            hintTmp.fontSizeMax = 22;
            UIHelper.ApplyCrispText(hintTmp);

            styledPauseOverlay.SetActive(false);
        }

        void BuildPauseButton(
            GameObject parent,
            string text,
            float yMin,
            float yMax,
            UnityEngine.Events.UnityAction onClick
        )
        {
            GameObject btn = UIHelper.CreateChild(parent, "Btn_" + text);
            RectTransform btnRect = btn.AddComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0.15f, yMin);
            btnRect.anchorMax = new Vector2(0.85f, yMax);
            btnRect.offsetMin = Vector2.zero;
            btnRect.offsetMax = Vector2.zero;

            Image btnBorder = btn.AddComponent<Image>();
            btnBorder.color = UIHelper.GOLD * 0.4f;

            GameObject btnInner = UIHelper.CreateChild(btn, "Inner");
            RectTransform biRect = btnInner.AddComponent<RectTransform>();
            biRect.anchorMin = Vector2.zero;
            biRect.anchorMax = Vector2.one;
            biRect.offsetMin = new Vector2(2, 2);
            biRect.offsetMax = new Vector2(-2, -2);
            Image biImg = btnInner.AddComponent<Image>();
            biImg.color = new Color(0.06f, 0.05f, 0.02f, 0.95f);

            GameObject txtObj = UIHelper.CreateChild(btnInner, "Text");
            RectTransform txtRect = txtObj.AddComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 40;
            tmp.color = UIHelper.GOLD;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 20;
            tmp.fontSizeMax = 40;
            UIHelper.ApplyCrispText(tmp);

            Button button = btn.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
        }

        public void Pause()
        {
            isPaused = true;
            Time.timeScale = 0f;
            styledPauseOverlay.SetActive(true);

            if (backgroundMusic != null && backgroundMusic.isPlaying)
            {
                backgroundMusic.Pause();
            }
        }

        public void Resume()
        {
            isPaused = false;
            Time.timeScale = 1f;
            styledPauseOverlay.SetActive(false);

            if (backgroundMusic != null)
            {
                backgroundMusic.UnPause();
            }
        }

        public void Restart()
        {
            isPaused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void QuitToMenu()
        {
            isPaused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene("Main Menu");
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
