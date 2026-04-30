using Prototype4.Combat;
using Prototype4.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Prototype4.UI
{
    public class GameStatsManager : Singleton<GameStatsManager>
    {
        [Header("Game Stats")]
        [SerializeField]
        private int enemiesKilled = 0;

        [SerializeField]
        private int wavesCompleted = 0;

        [SerializeField]
        private float survivalTime = 0f;

        [SerializeField]
        private int shotsHit = 0;

        [SerializeField]
        private int shotsFired = 0;

        [SerializeField]
        private int shotsResolved = 0;

        public int EnemiesKilled => enemiesKilled;
        public int WavesCompleted => wavesCompleted;
        public float SurvivalTime => survivalTime;
        public int ShotsHit => shotsHit;
        public int ShotsFired => shotsFired;
        public int ShotsResolved => shotsResolved;

        private bool gameEnded = false;
        private bool gameStarted = false;
        private float gameStartTime;

        private GameObject styledOverlay;
        private TextMeshProUGUI styledTitleText;
        private TextMeshProUGUI styledStatsText;
        private static readonly Color RED_ACCENT = new Color(0.9f, 0.2f, 0.2f, 1f);

        void OnEnable()
        {
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
            GameEvents.OnShotFired += HandleShotFired;
            GameEvents.OnShotResolved += HandleShotResolved;
            GameEvents.OnPlayerDied += ShowLoseScreen;
        }

        void OnDisable()
        {
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
            GameEvents.OnShotFired -= HandleShotFired;
            GameEvents.OnShotResolved -= HandleShotResolved;
            GameEvents.OnPlayerDied -= ShowLoseScreen;
        }

        void HandleEnemyKilled(Enemy enemy) => enemiesKilled++;

        void HandleShotFired() => shotsFired++;

        void HandleShotResolved(bool hit)
        {
            shotsResolved++;
            if (hit)
                shotsHit++;
        }

        void Start()
        {
            BuildStyledOverlay();
        }

        void Update()
        {
            if (gameStarted && !gameEnded)
                survivalTime = Time.time - gameStartTime;
        }

        public void StartTimer()
        {
            if (!gameStarted)
            {
                gameStarted = true;
                gameStartTime = Time.time;
            }
        }

        public void CompleteWave(int waveNumber)
        {
            wavesCompleted = waveNumber;
        }

        public float GetAccuracy()
        {
            return shotsResolved > 0 ? (shotsHit / (float)shotsResolved) * 100f : 0f;
        }

        public void ShowWinScreen()
        {
            if (gameEnded)
                return;
            gameEnded = true;
            Time.timeScale = 0f;
            ShowStyledScreen("VICTORY", UIHelper.GOLD);
        }

        public void ShowLoseScreen()
        {
            if (gameEnded)
                return;
            gameEnded = true;
            Time.timeScale = 0f;
            ShowStyledScreen("GAME OVER", RED_ACCENT);
        }

        void BuildStyledOverlay()
        {
            GameObject canvasObj = new GameObject("GameEndCanvas");
            canvasObj.transform.SetParent(transform);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            styledOverlay = new GameObject("Overlay");
            styledOverlay.transform.SetParent(canvasObj.transform, false);
            RectTransform overlayRect = styledOverlay.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;

            Image overlayBg = styledOverlay.AddComponent<Image>();
            overlayBg.color = new Color(0, 0, 0, 0.8f);

            GameObject frame = UIHelper.CreateChild(styledOverlay, "Frame");
            RectTransform frameRect = frame.AddComponent<RectTransform>();
            frameRect.anchorMin = new Vector2(0.2f, 0.15f);
            frameRect.anchorMax = new Vector2(0.8f, 0.85f);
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

            GameObject titleObj = UIHelper.CreateChild(inner, "Title");
            RectTransform titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 0.78f);
            titleRect.anchorMax = new Vector2(1, 0.95f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            styledTitleText = titleObj.AddComponent<TextMeshProUGUI>();
            styledTitleText.fontSize = 79;
            styledTitleText.color = UIHelper.GOLD;
            styledTitleText.alignment = TextAlignmentOptions.Center;
            styledTitleText.fontStyle = FontStyles.Bold;
            styledTitleText.enableAutoSizing = true;
            styledTitleText.fontSizeMin = 40;
            styledTitleText.fontSizeMax = 79;
            UIHelper.ApplyCrispText(styledTitleText);

            GameObject line = UIHelper.CreateChild(inner, "Line");
            RectTransform lineRect = line.AddComponent<RectTransform>();
            lineRect.anchorMin = new Vector2(0.15f, 0.77f);
            lineRect.anchorMax = new Vector2(0.85f, 0.77f);
            lineRect.sizeDelta = new Vector2(0, 2);
            Image lineImg = line.AddComponent<Image>();
            lineImg.color = UIHelper.GOLD_DIM;

            GameObject statsObj = UIHelper.CreateChild(inner, "Stats");
            RectTransform statsRect = statsObj.AddComponent<RectTransform>();
            statsRect.anchorMin = new Vector2(0.1f, 0.28f);
            statsRect.anchorMax = new Vector2(0.9f, 0.75f);
            statsRect.offsetMin = Vector2.zero;
            statsRect.offsetMax = Vector2.zero;

            styledStatsText = statsObj.AddComponent<TextMeshProUGUI>();
            styledStatsText.fontSize = 35;
            styledStatsText.color = UIHelper.TEXT_LIGHT;
            styledStatsText.alignment = TextAlignmentOptions.Center;
            styledStatsText.lineSpacing = 20;
            styledStatsText.enableAutoSizing = true;
            styledStatsText.fontSizeMin = 20;
            styledStatsText.fontSizeMax = 35;
            UIHelper.ApplyCrispText(styledStatsText);

            BuildStyledButton(inner, "RESTART", 0.05f, 0.30f, RestartGame);
            BuildStyledButton(inner, "MAIN MENU", 0.35f, 0.65f, ReturnToMenu);
            BuildStyledButton(inner, "QUIT GAME", 0.70f, 0.95f, QuitGame);

            GameObject bottomLine = UIHelper.CreateChild(inner, "BottomLine");
            RectTransform blRect = bottomLine.AddComponent<RectTransform>();
            blRect.anchorMin = new Vector2(0.1f, 0.24f);
            blRect.anchorMax = new Vector2(0.9f, 0.24f);
            blRect.sizeDelta = new Vector2(0, 1);
            Image blImg = bottomLine.AddComponent<Image>();
            blImg.color = UIHelper.GOLD_DIM * 0.5f;

            styledOverlay.SetActive(false);
        }

        GameObject BuildStyledButton(
            GameObject parent,
            string text,
            float xMin,
            float xMax,
            UnityEngine.Events.UnityAction onClick
        )
        {
            GameObject btn = UIHelper.CreateChild(parent, "Btn_" + text);
            RectTransform btnRect = btn.AddComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(xMin, 0.06f);
            btnRect.anchorMax = new Vector2(xMax, 0.20f);
            btnRect.offsetMin = Vector2.zero;
            btnRect.offsetMax = Vector2.zero;

            Image btnBorder = btn.AddComponent<Image>();
            btnBorder.color = UIHelper.GOLD * 0.5f;

            GameObject btnInner = UIHelper.CreateChild(btn, "Inner");
            RectTransform biRect = btnInner.AddComponent<RectTransform>();
            biRect.anchorMin = Vector2.zero;
            biRect.anchorMax = Vector2.one;
            biRect.offsetMin = new Vector2(2, 2);
            biRect.offsetMax = new Vector2(-2, -2);
            Image biImg = btnInner.AddComponent<Image>();
            biImg.color = new Color(0.1f, 0.08f, 0.02f, 0.95f);

            GameObject txtObj = UIHelper.CreateChild(btnInner, "Text");
            RectTransform txtRect = txtObj.AddComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;
            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 33;
            tmp.color = UIHelper.GOLD;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 18;
            tmp.fontSizeMax = 33;
            UIHelper.ApplyCrispText(tmp);

            Button button = btn.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);

            return btn;
        }

        void ShowStyledScreen(string title, Color titleColor)
        {
            int minutes = Mathf.FloorToInt(survivalTime / 60f);
            int seconds = Mathf.FloorToInt(survivalTime % 60f);
            float accuracy = GetAccuracy();

            styledTitleText.text = title;
            styledTitleText.color = titleColor;

            styledStatsText.text =
                $"Waves Completed  <color=#D4C06A>{wavesCompleted}</color>\n"
                + $"Enemies Killed  <color=#E05555>{enemiesKilled}</color>\n"
                + $"Survival Time  <color=#FFFFFF>{minutes:00}:{seconds:00}</color>\n"
                + $"Shots Fired  <color=#8BC6E0>{shotsFired}</color>\n"
                + $"Accuracy  <color=#B5E070>{accuracy:F1}%</color>";

            styledOverlay.SetActive(true);
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void ReturnToMenu()
        {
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
