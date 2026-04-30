using System.Collections;
using Prototype4.Core;
using Prototype4.Player;
using Prototype4.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Prototype4.UI
{
    /// <summary>
    /// Top-level HUD shown during active waves. Owns the stats bar, light/upgrade
    /// bars, announcements, pause button and last-stand timer. Delegates the
    /// minimap to <see cref="MinimapWidget"/> and the chest log to
    /// <see cref="ChestHistoryWidget"/>.
    /// </summary>
    public class InWaveStatsHUD : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        private PlayerController player;

        [SerializeField]
        private WaveSpawner waveSpawner;

        private Canvas hudCanvas;
        private GameObject statsBar;
        private TextMeshProUGUI killsText;
        private TextMeshProUGUI batteriesText;
        private TextMeshProUGUI waveText;
        private TextMeshProUGUI accuracyText;
        private TextMeshProUGUI timerText;

        private LayoutElement lightBarLayout;
        private RectTransform lightBarFill;
        private Image lightBarFillImage;
        private TextMeshProUGUI lightBarText;
        private float pixelsPerEnergy = 1.5f;

        private RectTransform upgradeBarFill;
        private Image upgradeBarFillImage;
        private TextMeshProUGUI upgradeBarText;

        private RectTransform countdownBarFill;
        private Image countdownBarFillImage;
        private CanvasGroup countdownBarGroup;
        private static readonly Color COUNTDOWN_NORMAL = new Color(0.6f, 0.5f, 0.15f);

        private GameObject pauseBtn;
        private Image pauseBtnBg;

        private GameObject muteBtn;
        private Image muteBtnBg;
        private Image speakerBodyImg;
        private Image speakerConeImg;
        private TextMeshProUGUI muteWavesText;
        private bool isMuted;

        private TextMeshProUGUI waveAnnouncementText;
        private CanvasGroup announcementGroup;

        private CanvasGroup statsCanvasGroup;
        private PauseManager pauseManager;

        private int displayedKills;
        private int displayedBatteries;

        private TextMeshProUGUI chestAnnouncementText;
        private CanvasGroup chestAnnouncementGroup;

        private TextMeshProUGUI lastStandTimerText;
        private CanvasGroup lastStandTimerGroup;

        private MinimapWidget minimapWidget;
        private ChestHistoryWidget chestHistoryWidget;
        private UpgradePanelWidget upgradePanelWidget;

        private static readonly Color RED = new Color(0.95f, 0.25f, 0.2f, 1f);

        // ------------------------------------------------------------------
        // Public API
        // ------------------------------------------------------------------

        /// <summary>
        /// Forwards rebuild request to the <see cref="MinimapWidget"/>.
        /// Called by <see cref="WaveSpawner"/> after map regeneration.
        /// </summary>
        public void RebuildMinimap()
        {
            if (minimapWidget != null)
                minimapWidget.RebuildMinimap();
        }

        // ------------------------------------------------------------------
        // Lifecycle
        // ------------------------------------------------------------------

        void OnEnable()
        {
            GameEvents.OnChestReward += HandleChestReward;
            GameEvents.OnChestAnnouncement += HandleChestAnnouncement;
        }

        void OnDisable()
        {
            GameEvents.OnChestReward -= HandleChestReward;
            GameEvents.OnChestAnnouncement -= HandleChestAnnouncement;
        }

        void Start()
        {
            if (player == null)
                player = FindFirstObjectByType<PlayerController>();
            if (waveSpawner == null)
                waveSpawner = FindFirstObjectByType<WaveSpawner>();
            pauseManager = FindFirstObjectByType<PauseManager>();

            CreateHUD();
        }

        void Update()
        {
            if (player == null)
                return;

            UpdateStats();
            UpdateLastStandTimer();

            if (
                muteBtn != null
                && Keyboard.current != null
                && Keyboard.current.vKey.wasPressedThisFrame
            )
                OnMuteClicked();

            Vector2 mousePos =
                Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

            if (pauseBtn != null && pauseBtnBg != null)
            {
                RectTransform btnRect = pauseBtn.GetComponent<RectTransform>();
                bool hovered = RectTransformUtility.RectangleContainsScreenPoint(
                    btnRect,
                    mousePos,
                    hudCanvas.worldCamera
                );
                Color target = hovered
                    ? new Color(0.2f, 0.15f, 0.05f, 0.95f)
                    : new Color(0.08f, 0.06f, 0.02f, 0.9f);
                pauseBtnBg.color = Color.Lerp(
                    pauseBtnBg.color,
                    target,
                    Time.unscaledDeltaTime * 8f
                );
            }

            if (muteBtn != null && muteBtnBg != null)
            {
                RectTransform btnRect = muteBtn.GetComponent<RectTransform>();
                bool hovered = RectTransformUtility.RectangleContainsScreenPoint(
                    btnRect,
                    mousePos,
                    hudCanvas.worldCamera
                );
                Color target = hovered
                    ? new Color(0.2f, 0.15f, 0.05f, 0.95f)
                    : new Color(0.08f, 0.06f, 0.02f, 0.9f);
                muteBtnBg.color = Color.Lerp(muteBtnBg.color, target, Time.unscaledDeltaTime * 8f);
            }
        }

        // ------------------------------------------------------------------
        // Event handlers
        // ------------------------------------------------------------------

        private void HandleChestReward(string text, Color color)
        {
            chestHistoryWidget?.AddReward(text, color);
        }

        private void HandleChestAnnouncement(string text, Color color)
        {
            ShowChestAnnouncement(text, color);
        }

        // ------------------------------------------------------------------
        // HUD creation
        // ------------------------------------------------------------------

        void CreateHUD()
        {
            GameObject canvasObj = new GameObject("InWaveStatsCanvas");
            canvasObj.transform.SetParent(transform);
            hudCanvas = canvasObj.AddComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.sortingOrder = 50;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // --- Stats bar ---
            statsBar = new GameObject("StatsBar");
            statsBar.transform.SetParent(canvasObj.transform, false);
            RectTransform barRect = statsBar.AddComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0, 1);
            barRect.anchorMax = new Vector2(1, 1);
            barRect.pivot = new Vector2(0.5f, 1);
            barRect.anchoredPosition = new Vector2(0, 0);
            barRect.sizeDelta = new Vector2(0, 90);

            Image barBg = statsBar.AddComponent<Image>();
            barBg.color = new Color(0.02f, 0.02f, 0.06f, 0.85f);

            statsCanvasGroup = statsBar.AddComponent<CanvasGroup>();
            statsCanvasGroup.alpha = 1f;

            GameObject accentLine = UIHelper.CreateChild(statsBar, "AccentLine");
            RectTransform accentRect = accentLine.AddComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0, 0);
            accentRect.anchorMax = new Vector2(1, 0);
            accentRect.pivot = new Vector2(0.5f, 0);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(0, 3);
            Image accentImg = accentLine.AddComponent<Image>();
            accentImg.color = new Color(0.78f, 0.63f, 0.2f, 0.7f);

            GameObject statsRow = UIHelper.CreateChild(statsBar, "StatsRow");
            RectTransform rowRect = statsRow.AddComponent<RectTransform>();
            rowRect.anchorMin = Vector2.zero;
            rowRect.anchorMax = Vector2.one;
            rowRect.offsetMin = new Vector2(10, 14);
            rowRect.offsetMax = new Vector2(-100, -4);

            HorizontalLayoutGroup layout = statsRow.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 30;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            layout.padding = new RectOffset(8, 8, 0, 0);

            BuildPauseButton(statsRow);

            timerText = CreateStatElement(
                statsRow,
                "TIME",
                "00:00",
                new Color(0.95f, 0.95f, 0.95f),
                150
            );
            waveText = CreateStatElement(statsRow, "WAVE", "-", new Color(0.9f, 0.85f, 0.65f), 120);
            killsText = CreateStatElement(statsRow, "KILLS", "0", new Color(0.9f, 0.3f, 0.3f), 120);
            batteriesText = CreateStatElement(
                statsRow,
                "BATTERIES",
                "0",
                new Color(0.3f, 0.8f, 0.95f),
                150
            );
            accuracyText = CreateStatElement(
                statsRow,
                "ACCURACY",
                "0%",
                new Color(0.7f, 0.9f, 0.5f),
                140
            );

            CreateLightBarElement(statsRow);
            CreateUpgradeBarElement(statsRow);

            BuildMuteButton(statsBar);
            CreateCountdownBar(canvasObj);

            // --- Wave announcement ---
            GameObject announcementObj = new GameObject("WaveAnnouncement");
            announcementObj.transform.SetParent(canvasObj.transform, false);
            RectTransform annRect = announcementObj.AddComponent<RectTransform>();
            annRect.anchorMin = new Vector2(0.15f, 0.35f);
            annRect.anchorMax = new Vector2(0.85f, 0.65f);
            annRect.offsetMin = Vector2.zero;
            annRect.offsetMax = Vector2.zero;

            announcementGroup = announcementObj.AddComponent<CanvasGroup>();
            announcementGroup.alpha = 0;

            waveAnnouncementText = announcementObj.AddComponent<TextMeshProUGUI>();
            waveAnnouncementText.text = "";
            waveAnnouncementText.fontSize = 99;
            waveAnnouncementText.color = RED;
            waveAnnouncementText.alignment = TextAlignmentOptions.Center;
            waveAnnouncementText.fontStyle = FontStyles.Bold;
            waveAnnouncementText.characterSpacing = -8;
            waveAnnouncementText.enableAutoSizing = true;
            waveAnnouncementText.fontSizeMin = 44;
            waveAnnouncementText.fontSizeMax = 99;
            UIHelper.ApplyCrispText(waveAnnouncementText);

            // --- Chest announcement ---
            GameObject chestAnnObj = new GameObject("ChestAnnouncement");
            chestAnnObj.transform.SetParent(canvasObj.transform, false);
            RectTransform chestAnnRect = chestAnnObj.AddComponent<RectTransform>();
            chestAnnRect.anchorMin = new Vector2(0.2f, 0.585f);
            chestAnnRect.anchorMax = new Vector2(0.8f, 0.685f);
            chestAnnRect.offsetMin = Vector2.zero;
            chestAnnRect.offsetMax = Vector2.zero;

            chestAnnouncementGroup = chestAnnObj.AddComponent<CanvasGroup>();
            chestAnnouncementGroup.alpha = 0;

            chestAnnouncementText = chestAnnObj.AddComponent<TextMeshProUGUI>();
            chestAnnouncementText.text = "";
            chestAnnouncementText.fontSize = 52;
            chestAnnouncementText.alignment = TextAlignmentOptions.Center;
            chestAnnouncementText.fontStyle = FontStyles.Bold;
            chestAnnouncementText.characterSpacing = -4;
            chestAnnouncementText.enableAutoSizing = true;
            chestAnnouncementText.fontSizeMin = 28;
            chestAnnouncementText.fontSizeMax = 52;
            UIHelper.ApplyCrispText(chestAnnouncementText);

            // --- Last-stand timer ---
            CreateLastStandTimer(canvasObj);

            // --- Delegated widgets ---
            minimapWidget = gameObject.AddComponent<MinimapWidget>();
            minimapWidget.Initialize(hudCanvas, player.transform);

            chestHistoryWidget = new ChestHistoryWidget(canvasObj);

            upgradePanelWidget = gameObject.AddComponent<UpgradePanelWidget>();
            upgradePanelWidget.Initialize(hudCanvas);
        }

        // ------------------------------------------------------------------
        // Wave countdown bar
        // ------------------------------------------------------------------

        void CreateCountdownBar(GameObject canvasObj)
        {
            const float barHeight = 10f;
            const float borderW = 4f;
            const float topY = -(90f + 15f);
            const float inset = 362f + 50f;

            GameObject wrapper = UIHelper.CreateChild(canvasObj, "CountdownBar");
            RectTransform wrapRect = wrapper.AddComponent<RectTransform>();
            wrapRect.anchorMin = new Vector2(0, 1);
            wrapRect.anchorMax = new Vector2(1, 1);
            wrapRect.offsetMin = new Vector2(inset - borderW, topY - barHeight - borderW * 2f);
            wrapRect.offsetMax = new Vector2(-(inset - borderW), topY);

            countdownBarGroup = wrapper.AddComponent<CanvasGroup>();
            countdownBarGroup.alpha = 1f;

            Image borderImg = wrapper.AddComponent<Image>();
            borderImg.color = new Color(0.15f, 0.12f, 0.04f, 0.95f);

            GameObject inner = UIHelper.CreateChild(wrapper, "Inner");
            RectTransform innerRect = inner.AddComponent<RectTransform>();
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(borderW, borderW);
            innerRect.offsetMax = new Vector2(-borderW, -borderW);

            Image bgImg = inner.AddComponent<Image>();
            bgImg.color = new Color(0.1f, 0.08f, 0.02f, 0.95f);

            GameObject fill = UIHelper.CreateChild(inner, "Fill");
            countdownBarFill = fill.AddComponent<RectTransform>();
            countdownBarFill.anchorMin = Vector2.zero;
            countdownBarFill.anchorMax = new Vector2(1, 1);
            countdownBarFill.pivot = new Vector2(0, 0.5f);
            countdownBarFill.offsetMin = Vector2.zero;
            countdownBarFill.offsetMax = Vector2.zero;

            countdownBarFillImage = fill.AddComponent<Image>();
            countdownBarFillImage.color = COUNTDOWN_NORMAL;
        }

        // ------------------------------------------------------------------
        // Last-stand timer creation
        // ------------------------------------------------------------------

        void CreateLastStandTimer(GameObject canvasObj)
        {
            GameObject timerObj = new GameObject("LastStandTimer");
            timerObj.transform.SetParent(canvasObj.transform, false);
            RectTransform timerRect = timerObj.AddComponent<RectTransform>();
            timerRect.anchorMin = new Vector2(0.5f, 1);
            timerRect.anchorMax = new Vector2(0.5f, 1);
            timerRect.pivot = new Vector2(0.5f, 1);
            timerRect.anchoredPosition = new Vector2(0, -120);
            timerRect.sizeDelta = new Vector2(196, 72);

            lastStandTimerGroup = timerObj.AddComponent<CanvasGroup>();
            lastStandTimerGroup.alpha = 0;

            float bw = 8f;
            Color borderColor = Color.black;
            CreateTimerBorder(
                timerObj,
                "BorderTop",
                new Vector2(0, 1),
                new Vector2(1, 1),
                new Vector2(0.5f, 1),
                new Vector2(0, bw),
                borderColor
            );
            CreateTimerBorder(
                timerObj,
                "BorderBot",
                new Vector2(0, 0),
                new Vector2(1, 0),
                new Vector2(0.5f, 0),
                new Vector2(0, bw),
                borderColor
            );
            CreateTimerBorder(
                timerObj,
                "BorderL",
                new Vector2(0, 0),
                new Vector2(0, 1),
                new Vector2(0, 0.5f),
                new Vector2(bw, 0),
                borderColor
            );
            CreateTimerBorder(
                timerObj,
                "BorderR",
                new Vector2(1, 0),
                new Vector2(1, 1),
                new Vector2(1, 0.5f),
                new Vector2(bw, 0),
                borderColor
            );

            Image timerBg = timerObj.AddComponent<Image>();
            timerBg.color = RED;

            GameObject timerTextObj = UIHelper.CreateChild(timerObj, "Text");
            RectTransform timerTextRect = timerTextObj.AddComponent<RectTransform>();
            timerTextRect.anchorMin = Vector2.zero;
            timerTextRect.anchorMax = Vector2.one;
            timerTextRect.offsetMin = Vector2.zero;
            timerTextRect.offsetMax = Vector2.zero;

            lastStandTimerText = timerTextObj.AddComponent<TextMeshProUGUI>();
            lastStandTimerText.text = "";
            lastStandTimerText.fontSize = 65;
            lastStandTimerText.color = Color.black;
            lastStandTimerText.alignment = TextAlignmentOptions.Center;
            lastStandTimerText.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(lastStandTimerText);
        }

        // ------------------------------------------------------------------
        // Pause button
        // ------------------------------------------------------------------

        void BuildPauseButton(GameObject parent)
        {
            pauseBtn = UIHelper.CreateChild(parent, "PauseBtn");
            RectTransform btnRect = pauseBtn.AddComponent<RectTransform>();
            btnRect.sizeDelta = new Vector2(80, 70);

            LayoutElement le = pauseBtn.AddComponent<LayoutElement>();
            le.preferredWidth = 80;
            le.minWidth = 60;

            Image border = pauseBtn.AddComponent<Image>();
            border.color = new Color(0.6f, 0.5f, 0.15f, 0.5f);

            GameObject inner = UIHelper.CreateChild(pauseBtn, "Inner");
            RectTransform innerRect = inner.AddComponent<RectTransform>();
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(2, 2);
            innerRect.offsetMax = new Vector2(-2, -2);
            pauseBtnBg = inner.AddComponent<Image>();
            pauseBtnBg.color = new Color(0.08f, 0.06f, 0.02f, 0.9f);

            GameObject txtObj = UIHelper.CreateChild(inner, "Icon");
            RectTransform txtRect = txtObj.AddComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;
            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = "||";
            tmp.fontSize = 35;
            tmp.color = UIHelper.GOLD;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(tmp);

            Button btn = pauseBtn.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(OnPauseClicked);
        }

        void OnPauseClicked()
        {
            if (pauseManager != null)
                pauseManager.Pause();
        }

        // ------------------------------------------------------------------
        // Mute button
        // ------------------------------------------------------------------

        void BuildMuteButton(GameObject parent)
        {
            isMuted = AudioListener.volume < 0.5f;

            muteBtn = UIHelper.CreateChild(parent, "MuteBtn");
            RectTransform btnRect = muteBtn.AddComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(1, 0);
            btnRect.anchorMax = new Vector2(1, 1);
            btnRect.pivot = new Vector2(1, 0.5f);
            btnRect.offsetMin = new Vector2(-94, 14);
            btnRect.offsetMax = new Vector2(-14, -4);

            Image border = muteBtn.AddComponent<Image>();
            border.color = new Color(0.6f, 0.5f, 0.15f, 0.5f);

            GameObject inner = UIHelper.CreateChild(muteBtn, "Inner");
            RectTransform innerRect = inner.AddComponent<RectTransform>();
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(2, 2);
            innerRect.offsetMax = new Vector2(-2, -2);
            muteBtnBg = inner.AddComponent<Image>();
            muteBtnBg.color = new Color(0.08f, 0.06f, 0.02f, 0.9f);

            Color iconColor = isMuted ? RED : UIHelper.GOLD;

            GameObject body = UIHelper.CreateChild(inner, "SpeakerBody");
            RectTransform bodyRect = body.AddComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0.24f, 0.33f);
            bodyRect.anchorMax = new Vector2(0.34f, 0.67f);
            bodyRect.offsetMin = Vector2.zero;
            bodyRect.offsetMax = Vector2.zero;
            speakerBodyImg = body.AddComponent<Image>();
            speakerBodyImg.color = iconColor;

            GameObject cone = UIHelper.CreateChild(inner, "SpeakerCone");
            RectTransform coneRect = cone.AddComponent<RectTransform>();
            coneRect.anchorMin = new Vector2(0.34f, 0.22f);
            coneRect.anchorMax = new Vector2(0.48f, 0.78f);
            coneRect.offsetMin = Vector2.zero;
            coneRect.offsetMax = Vector2.zero;
            speakerConeImg = cone.AddComponent<Image>();
            speakerConeImg.color = iconColor;

            GameObject waves = UIHelper.CreateChild(inner, "Waves");
            RectTransform wavesRect = waves.AddComponent<RectTransform>();
            wavesRect.anchorMin = new Vector2(0.39f, 0f);
            wavesRect.anchorMax = new Vector2(0.95f, 1f);
            wavesRect.offsetMin = Vector2.zero;
            wavesRect.offsetMax = Vector2.zero;
            muteWavesText = waves.AddComponent<TextMeshProUGUI>();
            muteWavesText.text = isMuted ? "X" : "))";
            muteWavesText.fontSize = 24;
            muteWavesText.color = iconColor;
            muteWavesText.alignment = TextAlignmentOptions.Center;
            muteWavesText.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(muteWavesText);

            Button btn = muteBtn.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(OnMuteClicked);
        }

        void OnMuteClicked()
        {
            isMuted = !isMuted;
            AudioListener.volume = isMuted ? 0f : 1f;
            Color c = isMuted ? RED : UIHelper.GOLD;
            speakerBodyImg.color = c;
            speakerConeImg.color = c;
            muteWavesText.text = isMuted ? "X" : "))";
            muteWavesText.color = c;
        }

        // ------------------------------------------------------------------
        // Announcements
        // ------------------------------------------------------------------

        public void ShowAnnouncement(string message, float duration)
        {
            StartCoroutine(RunAnnouncement(message, duration));
        }

        void ShowChestAnnouncement(string text, Color color)
        {
            StartCoroutine(RunChestAnnouncement(text, color));
        }

        IEnumerator RunAnnouncement(string message, float duration)
        {
            waveAnnouncementText.text = message;

            float fadeIn = 0.25f;
            float elapsed = 0f;
            while (elapsed < fadeIn)
            {
                elapsed += Time.deltaTime;
                announcementGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeIn);
                yield return null;
            }
            announcementGroup.alpha = 1f;

            yield return new WaitForSeconds(duration);

            float fadeElapsed = 0f;
            float fadeDuration = 0.2f;
            while (fadeElapsed < fadeDuration)
            {
                fadeElapsed += Time.deltaTime;
                announcementGroup.alpha = Mathf.Lerp(1f, 0f, fadeElapsed / fadeDuration);
                yield return null;
            }
            announcementGroup.alpha = 0;
        }

        IEnumerator RunChestAnnouncement(string text, Color color)
        {
            chestAnnouncementText.text = text;
            chestAnnouncementText.color = color;

            float fadeIn = 0.25f;
            float elapsed = 0f;
            while (elapsed < fadeIn)
            {
                elapsed += Time.deltaTime;
                chestAnnouncementGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeIn);
                yield return null;
            }
            chestAnnouncementGroup.alpha = 1f;

            yield return new WaitForSeconds(1f);

            elapsed = 0f;
            float fadeOut = 0.3f;
            while (elapsed < fadeOut)
            {
                elapsed += Time.deltaTime;
                chestAnnouncementGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeOut);
                yield return null;
            }
            chestAnnouncementGroup.alpha = 0;
        }

        // ------------------------------------------------------------------
        // Last-stand timer update
        // ------------------------------------------------------------------

        void UpdateLastStandTimer()
        {
            if (lastStandTimerGroup == null || player == null)
                return;

            if (player.IsLastStand)
            {
                float remaining = player.LastStandEndTime - Time.time;
                if (remaining < 0f)
                    remaining = 0f;
                lastStandTimerText.text = remaining.ToString("F1");
                lastStandTimerGroup.alpha = 1f;
            }
            else
            {
                lastStandTimerGroup.alpha = 0f;
            }
        }

        // ------------------------------------------------------------------
        // Stats update
        // ------------------------------------------------------------------

        void UpdateStats()
        {
            if (waveSpawner != null)
            {
                if (waveSpawner.IsWaveActive)
                {
                    float timeRemaining = waveSpawner.WaveEndTime - Time.time;
                    if (timeRemaining < 0)
                        timeRemaining = 0;
                    int seconds = Mathf.FloorToInt(timeRemaining);
                    int centiseconds = Mathf.FloorToInt((timeRemaining * 100) % 100);
                    timerText.text = string.Format("{0:00}:{1:00}", seconds, centiseconds);

                    if (countdownBarFill != null && waveSpawner.CurrentWaveDuration > 0f)
                    {
                        bool isLastStand = player != null && player.IsLastStand;
                        if (countdownBarGroup != null)
                            countdownBarGroup.alpha = isLastStand ? 0f : 1f;

                        float fill = timeRemaining / waveSpawner.CurrentWaveDuration;
                        countdownBarFill.anchorMax = new Vector2(fill, 1);
                    }
                }
                else
                {
                    timerText.text = "00:00";
                    if (countdownBarFill != null)
                        countdownBarFill.anchorMax = new Vector2(1, 1);
                    if (countdownBarGroup != null)
                        countdownBarGroup.alpha = 1f;
                }
                waveText.text =
                    waveSpawner.CurrentWave > 0 ? waveSpawner.CurrentWave.ToString() : "-";
            }

            if (player != null && lightBarLayout != null && lightBarFill != null)
            {
                float currentLight = player.CurrentLightEnergy;
                float maxLight = player.MaxLightEnergy;

                float targetContainerWidth = maxLight * pixelsPerEnergy;
                lightBarLayout.preferredWidth = targetContainerWidth;

                float safeMax = (maxLight > 0) ? maxLight : 1f;
                float fillAmount = Mathf.Clamp01(currentLight / safeMax);

                float fillWidth = (targetContainerWidth - 4f) * fillAmount;
                lightBarFill.sizeDelta = new Vector2(fillWidth, lightBarFill.sizeDelta.y);

                if (fillAmount > 0.5f)
                    lightBarFillImage.color = new Color(0.2f, 1f, 0.2f);
                else if (fillAmount > 0.25f)
                    lightBarFillImage.color = new Color(1f, 1f, 0.2f);
                else
                    lightBarFillImage.color = new Color(1f, 0.2f, 0.2f);

                int roundedCurrent = Mathf.CeilToInt(currentLight);
                int roundedMax = Mathf.CeilToInt(maxLight);
                lightBarText.text = $"{roundedCurrent} / {roundedMax}";
            }

            if (GameStatsManager.Instance == null)
                return;

            int kills = GameStatsManager.Instance.EnemiesKilled;
            int batteries = player.BatteryCurrency;
            float accuracy = GameStatsManager.Instance.GetAccuracy();

            displayedKills = AnimateInt(displayedKills, kills);
            displayedBatteries = AnimateInt(displayedBatteries, batteries);

            killsText.text = displayedKills.ToString();
            batteriesText.text = displayedBatteries.ToString();
            accuracyText.text = $"{accuracy:F0}%";

            if (waveSpawner != null && upgradeBarFill != null)
            {
                int tIndex = waveSpawner.CurrentThresholdIndex;

                if (tIndex < waveSpawner.KillThresholds.Length)
                {
                    int nextThreshold = waveSpawner.KillThresholds[tIndex];
                    int killsSinceLastChest = kills - waveSpawner.KillsAtLastUpgrade;
                    float progress = Mathf.Clamp01((float)killsSinceLastChest / nextThreshold);

                    upgradeBarFill.sizeDelta = new Vector2(
                        156f * progress,
                        upgradeBarFill.sizeDelta.y
                    );
                    upgradeBarText.text = $"{killsSinceLastChest} / {nextThreshold}";
                }
                else
                {
                    upgradeBarFill.sizeDelta = new Vector2(156f, upgradeBarFill.sizeDelta.y);
                    upgradeBarText.text = "MAXED";
                }
            }
        }

        int AnimateInt(int current, int target)
        {
            if (current == target)
                return current;
            int diff = target - current;
            int step = Mathf.Max(1, Mathf.Abs(diff) / 5);
            return current + (diff > 0 ? step : -step);
        }

        // ------------------------------------------------------------------
        // Stat element / bar creation helpers
        // ------------------------------------------------------------------

        TextMeshProUGUI CreateStatElement(
            GameObject parent,
            string label,
            string value,
            Color valueColor,
            float width = 160
        )
        {
            GameObject container = UIHelper.CreateChild(parent, "Stat_" + label);
            RectTransform containerRect = container.AddComponent<RectTransform>();
            containerRect.sizeDelta = new Vector2(width, 80);

            LayoutElement le = container.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width * 0.7f;

            GameObject labelObj = UIHelper.CreateChild(container, "Label");
            RectTransform labelRect = labelObj.AddComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0, 0.5f);
            labelRect.anchorMax = new Vector2(1, 1);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            TextMeshProUGUI labelTmp = labelObj.AddComponent<TextMeshProUGUI>();
            labelTmp.text = label;
            labelTmp.fontSize = 20;
            labelTmp.color = new Color(0.5f, 0.5f, 0.55f, 0.9f);
            labelTmp.alignment = TextAlignmentOptions.BottomLeft;
            labelTmp.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(labelTmp);

            GameObject valueObj = UIHelper.CreateChild(container, "Value");
            RectTransform valueRect = valueObj.AddComponent<RectTransform>();
            valueRect.anchorMin = new Vector2(0, 0);
            valueRect.anchorMax = new Vector2(1, 0.5f);
            valueRect.offsetMin = Vector2.zero;
            valueRect.offsetMax = Vector2.zero;

            TextMeshProUGUI valueTmp = valueObj.AddComponent<TextMeshProUGUI>();
            valueTmp.text = value;
            valueTmp.fontSize = 35;
            valueTmp.color = valueColor;
            valueTmp.alignment = TextAlignmentOptions.TopLeft;
            valueTmp.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(valueTmp);

            valueRect.offsetMin += new Vector2(0, 7);
            valueRect.offsetMax += new Vector2(0, 7);

            return valueTmp;
        }

        void CreateLightBarElement(GameObject parent)
        {
            GameObject container = UIHelper.CreateChild(parent, "Stat_LIGHTBAR");

            lightBarLayout = container.AddComponent<LayoutElement>();
            lightBarLayout.preferredWidth = 150;
            lightBarLayout.minWidth = 100;

            GameObject labelObj = UIHelper.CreateChild(container, "Label");
            RectTransform labelRect = labelObj.AddComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0, 0.48f);
            labelRect.anchorMax = new Vector2(1, 1);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            TextMeshProUGUI labelTmp = labelObj.AddComponent<TextMeshProUGUI>();
            labelTmp.text = "LIGHT";
            labelTmp.fontSize = 20;
            labelTmp.color = new Color(0.5f, 0.5f, 0.55f, 0.9f);
            labelTmp.alignment = TextAlignmentOptions.BottomLeft;
            labelTmp.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(labelTmp);

            GameObject bgObj = UIHelper.CreateChild(container, "Bg");
            RectTransform bgRect = bgObj.AddComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0, 0.1f);
            bgRect.anchorMax = new Vector2(0.95f, 0.45f);
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.05f, 0.08f, 0.9f);

            GameObject fillObj = UIHelper.CreateChild(bgObj, "Fill");
            lightBarFill = fillObj.AddComponent<RectTransform>();
            lightBarFill.anchorMin = new Vector2(0, 0);
            lightBarFill.anchorMax = new Vector2(0, 1);
            lightBarFill.pivot = new Vector2(0, 0.5f);
            lightBarFill.offsetMin = new Vector2(2, 2);
            lightBarFill.offsetMax = new Vector2(0, -2);
            lightBarFill.sizeDelta = new Vector2(146, 0);

            lightBarFillImage = fillObj.AddComponent<Image>();
            lightBarFillImage.color = new Color(0.2f, 1f, 0.2f);

            GameObject textObj = UIHelper.CreateChild(bgObj, "Text");
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            lightBarText = textObj.AddComponent<TextMeshProUGUI>();
            lightBarText.text = "100 / 100";
            lightBarText.fontSize = 20;
            lightBarText.color = Color.white;
            lightBarText.alignment = TextAlignmentOptions.Center;
            lightBarText.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(lightBarText);
        }

        void CreateUpgradeBarElement(GameObject parent)
        {
            GameObject container = UIHelper.CreateChild(parent, "Stat_UPGRADEBAR");

            LayoutElement layout = container.AddComponent<LayoutElement>();
            layout.preferredWidth = 200;
            layout.minWidth = 160;

            GameObject labelObj = UIHelper.CreateChild(container, "Label");
            RectTransform labelRect = labelObj.AddComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0, 0.48f);
            labelRect.anchorMax = new Vector2(1, 1);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            TextMeshProUGUI labelTmp = labelObj.AddComponent<TextMeshProUGUI>();
            labelTmp.text = "NEXT CHEST";
            labelTmp.fontSize = 20;
            labelTmp.color = new Color(0.8f, 0.6f, 0.2f, 0.9f);
            labelTmp.alignment = TextAlignmentOptions.BottomLeft;
            labelTmp.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(labelTmp);

            GameObject bgObj = UIHelper.CreateChild(container, "Bg");
            RectTransform bgRect = bgObj.AddComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0, 0.1f);
            bgRect.anchorMax = new Vector2(0.95f, 0.45f);
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.05f, 0.08f, 0.9f);

            GameObject fillObj = UIHelper.CreateChild(bgObj, "Fill");
            upgradeBarFill = fillObj.AddComponent<RectTransform>();
            upgradeBarFill.anchorMin = new Vector2(0, 0);
            upgradeBarFill.anchorMax = new Vector2(0, 1);
            upgradeBarFill.pivot = new Vector2(0, 0.5f);
            upgradeBarFill.offsetMin = new Vector2(2, 2);
            upgradeBarFill.offsetMax = new Vector2(0, -2);
            upgradeBarFill.sizeDelta = new Vector2(0, 0);

            upgradeBarFillImage = fillObj.AddComponent<Image>();
            upgradeBarFillImage.color = new Color(0.9f, 0.7f, 0.2f);

            GameObject textObj = UIHelper.CreateChild(bgObj, "Text");
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            upgradeBarText = textObj.AddComponent<TextMeshProUGUI>();
            upgradeBarText.text = "0 / 5";
            upgradeBarText.fontSize = 20;
            upgradeBarText.color = Color.white;
            upgradeBarText.alignment = TextAlignmentOptions.Center;
            upgradeBarText.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(upgradeBarText);
        }

        // ------------------------------------------------------------------
        // Border helpers (shared with last-stand timer)
        // ------------------------------------------------------------------

        void CreateTimerBorder(
            GameObject parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 sizeDelta,
            Color color
        )
        {
            GameObject obj = UIHelper.CreateChild(parent, name);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = sizeDelta;
            Image img = obj.AddComponent<Image>();
            img.color = color;
        }
    }
}
