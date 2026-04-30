using System.Collections;
using System.Collections.Generic;
using Prototype4.Core;
using Prototype4.Items;
using Prototype4.Player;
using Prototype4.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Prototype4.UI
{
    public class InterWavePanelManager : MonoBehaviour
    {
        public enum ShopType
        {
            Initial,
            WaveEnd,
        }

        // ── Colours ─────────────────────────────────────────────────────
        private static readonly Color BG_PANEL = new Color(0.04f, 0.04f, 0.1f, 0.92f);
        private static readonly Color TEXT_DIM = new Color(0.5f, 0.48f, 0.42f, 1f);
        private static readonly Color PURCHASED_BG = new Color(0.08f, 0.08f, 0.08f, 0.7f);

        // ── Inspector references ────────────────────────────────────────
        [Header("References")]
        [SerializeField]
        private PlayerController player;

        [SerializeField]
        private WaveSpawner waveSpawner;

        [Header("Shop Settings")]
        public int rerollCost = 5;

        [Range(0f, 1f)]
        public float legendaryChance = 0.15f;

        [Range(0f, 1f)]
        public float epicChance = 0.35f;

        // ── Runtime state ───────────────────────────────────────────────
        private ShopType currentShopType;
        private int activeSlots = 4;

        private List<GameItem> allItems;
        private GameItem[] currentShopItems = new GameItem[4];
        private int[] currentShopCosts = new int[4];
        private bool[] slotPurchased = new bool[4];
        private bool panelOpen;
        private bool lotteryComplete;
        private bool hasChosenItem;
        private bool[] slotRevealed = new bool[4];
        private Coroutine lotteryCoroutine;
        private int purchaseCount = 0;
        private int[] baseShopCosts = new int[4];

        // ── UI handles ──────────────────────────────────────────────────
        private Canvas panelCanvas;
        private GameObject panelRoot;
        private CanvasGroup panelCanvasGroup;

        private TextMeshProUGUI mainTitleText;
        private TextMeshProUGUI batteryDisplayText;
        private GameObject[] drawnSlots = new GameObject[4];
        private TextMeshProUGUI[] drawnNames = new TextMeshProUGUI[4];
        private TextMeshProUGUI[] drawnDescs = new TextMeshProUGUI[4];
        private TextMeshProUGUI[] drawnCosts = new TextMeshProUGUI[4];
        private Image[] drawnIcons = new Image[4];
        private Image[] drawnBorders = new Image[4];
        private Image[] drawnBgs = new Image[4];
        private CanvasGroup[] drawnCanvasGroups = new CanvasGroup[4];

        private GameObject continueButton;
        private CanvasGroup continueBtnGroup;
        private TextMeshProUGUI continueBtnText;
        private Coroutine countdownCoroutine;
        private GameObject rerollButton;
        private CanvasGroup rerollBtnGroup;

        // ─────────────────────────────────────────────────────────────────
        //  Lifecycle
        // ─────────────────────────────────────────────────────────────────

        void Start()
        {
            if (player == null)
                player = FindFirstObjectByType<PlayerController>();
            if (waveSpawner == null)
                waveSpawner = FindFirstObjectByType<WaveSpawner>();

            if (ItemDatabase.purchasedMutations != null)
                ItemDatabase.purchasedMutations.Clear();

            allItems = ItemDatabase.GetAllItems();
            BuildUI();
            panelRoot.SetActive(false);
        }

        void Update()
        {
            if (!panelOpen || Keyboard.current == null)
                return;

            if (
                Keyboard.current.fKey.wasPressedThisFrame
                && continueButton != null
                && continueButton.activeSelf
            )
            {
                OnContinueClicked();
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  Public API
        // ─────────────────────────────────────────────────────────────────

        public void ShowPanel(ShopType type)
        {
            if (panelOpen)
                return;
            panelOpen = true;

            if (countdownCoroutine != null)
            {
                StopCoroutine(countdownCoroutine);
                countdownCoroutine = null;
            }

            currentShopType = type;
            Time.timeScale = 0f;
            panelRoot.SetActive(true);

            if (player != null)
                player.SetFreezeWeapon(true);

            StartCoroutine(FadeIn());
            lotteryCoroutine = StartCoroutine(RunLottery());
        }

        public void HidePanel()
        {
            if (!panelOpen)
                return;
            panelOpen = false;
            StartCoroutine(FadeOutAndClose());
        }

        // ─────────────────────────────────────────────────────────────────
        //  UI Construction (delegates to ShopSlotBuilder)
        // ─────────────────────────────────────────────────────────────────

        void BuildUI()
        {
            // Canvas
            GameObject canvasObj = new GameObject("InterWavePanelCanvas");
            canvasObj.transform.SetParent(transform);
            panelCanvas = canvasObj.AddComponent<Canvas>();
            panelCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            panelCanvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Root overlay
            panelRoot = UIHelper.CreateChild(canvasObj, "PanelRoot");
            RectTransform rootRect = panelRoot.AddComponent<RectTransform>();
            ShopSlotBuilder.StretchFill(rootRect);
            Image rootBg = panelRoot.AddComponent<Image>();
            rootBg.color = new Color(0, 0, 0, 0.7f);
            panelCanvasGroup = panelRoot.AddComponent<CanvasGroup>();
            panelCanvasGroup.alpha = 0;

            // Main frame
            GameObject mainFrame = UIHelper.CreateChild(panelRoot, "MainFrame");
            RectTransform frameRect = mainFrame.AddComponent<RectTransform>();
            frameRect.anchorMin = new Vector2(0.1f, 0.15f);
            frameRect.anchorMax = new Vector2(0.9f, 0.85f);
            frameRect.offsetMin = Vector2.zero;
            frameRect.offsetMax = Vector2.zero;

            Image frameBorder = mainFrame.AddComponent<Image>();
            frameBorder.color = UIHelper.GOLD_DIM;

            // Inner background
            GameObject innerBg = UIHelper.CreateChild(mainFrame, "InnerBg");
            RectTransform innerRect = innerBg.AddComponent<RectTransform>();
            ShopSlotBuilder.StretchFill(innerRect);
            innerRect.offsetMin = new Vector2(3, 3);
            innerRect.offsetMax = new Vector2(-3, -3);
            Image innerImg = innerBg.AddComponent<Image>();
            innerImg.color = UIHelper.BG_DARK;

            // Title bar
            GameObject titleBar = UIHelper.CreateChild(mainFrame, "TitleBar");
            RectTransform titleRect = titleBar.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 0.88f);
            titleRect.anchorMax = new Vector2(1, 1);
            titleRect.offsetMin = new Vector2(3, 0);
            titleRect.offsetMax = new Vector2(-3, -3);
            Image titleBg = titleBar.AddComponent<Image>();
            titleBg.color = new Color(0.06f, 0.05f, 0.12f, 0.95f);

            // Title text
            GameObject titleTextObj = UIHelper.CreateChild(titleBar, "TitleText");
            RectTransform titleTextRect = titleTextObj.AddComponent<RectTransform>();
            ShopSlotBuilder.StretchFill(titleTextRect);
            mainTitleText = titleTextObj.AddComponent<TextMeshProUGUI>();
            mainTitleText.text = "WAVE COMPLETE - REWARDS";
            mainTitleText.fontSize = 53;
            mainTitleText.color = UIHelper.GOLD;
            mainTitleText.alignment = TextAlignmentOptions.Center;
            mainTitleText.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(mainTitleText);

            // Subtitle
            GameObject subtitleObj = UIHelper.CreateChild(mainFrame, "SubtitleText");
            RectTransform subtitleRect = subtitleObj.AddComponent<RectTransform>();
            subtitleRect.anchorMin = new Vector2(0, 0.80f);
            subtitleRect.anchorMax = new Vector2(1, 0.84f);
            subtitleRect.offsetMin = Vector2.zero;
            subtitleRect.offsetMax = Vector2.zero;
            TextMeshProUGUI subtitleTmp = subtitleObj.AddComponent<TextMeshProUGUI>();
            subtitleTmp.text = "EACH PURCHASE DOUBLES REMAINING PRICES!";
            subtitleTmp.fontSize = 26;
            subtitleTmp.color = new Color(0.9f, 0.4f, 0.4f, 1f);
            subtitleTmp.alignment = TextAlignmentOptions.Center;
            subtitleTmp.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(subtitleTmp);

            // Battery display
            GameObject batteryObj = UIHelper.CreateChild(titleBar, "BatteryText");
            RectTransform batteryRect = batteryObj.AddComponent<RectTransform>();
            batteryRect.anchorMin = new Vector2(0.75f, 0);
            batteryRect.anchorMax = new Vector2(0.98f, 1);
            batteryRect.offsetMin = Vector2.zero;
            batteryRect.offsetMax = Vector2.zero;
            batteryDisplayText = batteryObj.AddComponent<TextMeshProUGUI>();
            batteryDisplayText.fontSize = 40;
            batteryDisplayText.color = new Color(0.95f, 0.85f, 0.2f, 1f);
            batteryDisplayText.alignment = TextAlignmentOptions.Right;
            batteryDisplayText.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(batteryDisplayText);

            // Content area (holds slots)
            GameObject content = UIHelper.CreateChild(mainFrame, "Content");
            RectTransform contentRect = content.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 0);
            contentRect.anchorMax = new Vector2(1, 0.84f);
            contentRect.offsetMin = new Vector2(4, 4);
            contentRect.offsetMax = new Vector2(-4, 0);

            BuildStorefront(content);
            BuildActionButtons(mainFrame);
        }

        void BuildStorefront(GameObject parent)
        {
            for (int i = 0; i < 4; i++)
            {
                ShopSlotBuilder.BuildSlot(
                    parent,
                    i,
                    out Image border,
                    out Image bg,
                    out Image icon,
                    out TextMeshProUGUI nameText,
                    out TextMeshProUGUI descText,
                    out TextMeshProUGUI costText,
                    out CanvasGroup cg,
                    TryPurchaseSlot
                );

                drawnSlots[i] = border.gameObject; // root slot GO holds the border Image
                drawnBorders[i] = border;
                drawnBgs[i] = bg;
                drawnIcons[i] = icon;
                drawnNames[i] = nameText;
                drawnDescs[i] = descText;
                drawnCosts[i] = costText;
                drawnCanvasGroups[i] = cg;
            }
        }

        void BuildActionButtons(GameObject parent)
        {
            continueButton = ShopSlotBuilder.CreateStyledButton(
                parent,
                "ContinueButton",
                "CONTINUE",
                new Vector2(0.55f, 0.05f),
                new Vector2(0.85f, 0.18f),
                UIHelper.GOLD
            );
            continueBtnGroup = continueButton.GetComponent<CanvasGroup>();
            continueBtnText = continueButton.GetComponentInChildren<TextMeshProUGUI>();
            continueButton.GetComponent<Button>().onClick.AddListener(OnContinueClicked);

            Transform continueInner = continueButton.transform.Find("Border/Inner");
            GameObject fHint = UIHelper.CreateChild(continueInner.gameObject, "KeyHint");
            RectTransform fHintRect = fHint.AddComponent<RectTransform>();
            fHintRect.anchorMin = Vector2.zero;
            fHintRect.anchorMax = Vector2.one;
            fHintRect.offsetMin = Vector2.zero;
            fHintRect.offsetMax = Vector2.zero;
            TextMeshProUGUI fHintTmp = fHint.AddComponent<TextMeshProUGUI>();
            fHintTmp.text = "[F]";
            fHintTmp.fontSize = 18;
            fHintTmp.color = new Color(0.5f, 0.5f, 0.55f, 0.5f);
            fHintTmp.alignment = TextAlignmentOptions.BottomRight;
            fHintTmp.fontStyle = FontStyles.Bold;
            fHintTmp.margin = new Vector4(0, 0, 24, 12);
            UIHelper.ApplyCrispText(fHintTmp);

            rerollButton = ShopSlotBuilder.CreateStyledButton(
                parent,
                "RerollButton",
                $"REROLL ({rerollCost} BATT)",
                new Vector2(0.15f, 0.05f),
                new Vector2(0.45f, 0.18f),
                new Color(0.5f, 0.8f, 1f)
            );
            rerollBtnGroup = rerollButton.GetComponent<CanvasGroup>();
            rerollButton.GetComponent<Button>().onClick.AddListener(OnRerollClicked);
        }

        // ─────────────────────────────────────────────────────────────────
        //  Item Selection Helpers
        // ─────────────────────────────────────────────────────────────────

        private GameItem GetWeightedRandomItem(HashSet<string> excludedIds, out int selectedTier)
        {
            float roll = Random.value;
            int targetTier = 3;

            if (roll <= legendaryChance)
                targetTier = 1;
            else if (roll <= legendaryChance + epicChance)
                targetTier = 2;

            return GetRandomItemFromTier(targetTier, excludedIds, out selectedTier);
        }

        private GameItem GetRandomItemFromTier(
            int preferredTier,
            HashSet<string> excludedIds,
            out int actualTier
        )
        {
            actualTier = preferredTier;
            List<GameItem> tierItems = ItemDatabase.GetByTier(preferredTier);

            List<GameItem> available =
                tierItems != null
                    ? tierItems.FindAll(x => !excludedIds.Contains(x.id))
                    : new List<GameItem>();

            if (available.Count > 0)
                return available[Random.Range(0, available.Count)];

            for (int t = 1; t <= 3; t++)
            {
                List<GameItem> fallbackItems = ItemDatabase.GetByTier(t);
                List<GameItem> fallbackAvail =
                    fallbackItems != null
                        ? fallbackItems.FindAll(x => !excludedIds.Contains(x.id))
                        : new List<GameItem>();
                if (fallbackAvail.Count > 0)
                {
                    actualTier = t;
                    return fallbackAvail[Random.Range(0, fallbackAvail.Count)];
                }
            }
            return null;
        }

        private int GetScaledShopCost(int waveNumber)
        {
            return ChestConstants.BASE_SHOP_COST
                + ChestConstants.SHOP_COST_SLOPE * (waveNumber - 1);
        }

        // ─────────────────────────────────────────────────────────────────
        //  Lottery / Animation Coroutines
        // ─────────────────────────────────────────────────────────────────

        IEnumerator RunLottery()
        {
            lotteryComplete = false;
            hasChosenItem = false;
            for (int i = 0; i < 4; i++)
                slotRevealed[i] = false;

            if (continueBtnText != null)
                continueBtnText.text = "CONTINUE";

            continueButton.SetActive(false);
            rerollButton.SetActive(false);

            // --- NEW: Reset interactable state so it works on subsequent rerolls ---
            rerollButton.GetComponent<Button>().interactable = true;
            // -----------------------------------------------------------------------

            activeSlots = (currentShopType == ShopType.WaveEnd) ? 4 : 3;

            if (mainTitleText != null)
            {
                mainTitleText.text =
                    currentShopType == ShopType.Initial
                        ? "INITIAL PREPARATION"
                        : "WAVE COMPLETE - REWARDS";
            }

            float width = 0.22f;
            float gap = 0.024f;
            float totalW = activeSlots * width + (activeSlots - 1) * gap;
            float startX = (1f - totalW) / 2f;

            for (int i = 0; i < 4; i++)
            {
                if (i >= activeSlots)
                {
                    drawnSlots[i].SetActive(false);
                    continue;
                }

                drawnSlots[i].SetActive(true);
                RectTransform rt = drawnSlots[i].GetComponent<RectTransform>();
                float xMin = startX + i * (width + gap);

                rt.anchorMin = new Vector2(xMin, 0.23f);
                rt.anchorMax = new Vector2(xMin + width, 0.88f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                slotPurchased[i] = false;
                drawnCanvasGroups[i].alpha = 0.3f;
                drawnBorders[i].color = new Color(0.2f, 0.2f, 0.25f, 0.5f);
                drawnIcons[i].color = new Color(0.1f, 0.1f, 0.15f, 0.8f);
                drawnNames[i].text = "";
                drawnDescs[i].text = "";
                drawnCosts[i].text = "";

                Transform letterTransform = drawnSlots[i].transform.Find("Inner/Icon/Letter");
                if (letterTransform != null)
                {
                    TextMeshProUGUI letterText = letterTransform.GetComponent<TextMeshProUGUI>();
                    if (letterText != null)
                        letterText.text = "?";
                }
            }

            RefreshBatteryDisplay();
            yield return new WaitForSecondsRealtime(0.3f);

            HashSet<string> usedIds = new HashSet<string>();

            purchaseCount = 0;

            for (int i = 0; i < activeSlots; i++)
            {
                if (currentShopType == ShopType.Initial)
                {
                    currentShopItems[i] = GetRandomItemFromTier(3, usedIds, out int itemTier);
                    baseShopCosts[i] = 10; // Locked base price
                }
                else
                {
                    if (i < 3)
                    {
                        currentShopItems[i] = GetWeightedRandomItem(usedIds, out int itemTier);

                        // Fixed base prices as requested
                        int tierBaseCost = 10;
                        if (itemTier == 2)
                            tierBaseCost = 15;
                        else if (itemTier == 1)
                            tierBaseCost = 20;

                        baseShopCosts[i] = tierBaseCost;
                    }
                    else
                    {
                        // The 4th "Free" slot
                        currentShopItems[i] = GetRandomItemFromTier(3, usedIds, out int _);
                        baseShopCosts[i] = 0;
                    }
                }

                // Set current cost to base cost initially
                currentShopCosts[i] = baseShopCosts[i];

                if (currentShopItems[i] != null)
                    usedIds.Add(currentShopItems[i].id);
            }

            for (int i = 0; i < activeSlots; i++)
            {
                yield return StartCoroutine(
                    AnimateSlotDraw(i, currentShopItems[i], currentShopCosts[i])
                );
                slotRevealed[i] = true;
                if (hasChosenItem)
                    break;
                yield return new WaitForSecondsRealtime(0.1f);
            }

            lotteryComplete = true;
            lotteryCoroutine = null;

            RectTransform contRt = continueButton.GetComponent<RectTransform>();
            if (currentShopType == ShopType.WaveEnd)
            {
                contRt.anchorMin = new Vector2(0.55f, 0.05f);
                contRt.anchorMax = new Vector2(0.85f, 0.18f);
                rerollButton.SetActive(true);
            }
            else
            {
                contRt.anchorMin = new Vector2(0.35f, 0.05f);
                contRt.anchorMax = new Vector2(0.65f, 0.18f);
                rerollButton.SetActive(false);
            }

            contRt.offsetMin = Vector2.zero;
            contRt.offsetMax = Vector2.zero;

            continueButton.SetActive(true);

            RefreshShopUI();

            StartCoroutine(FadeCanvasGroup(continueBtnGroup, 0, 1, 0.4f));
            if (currentShopType == ShopType.WaveEnd)
                StartCoroutine(FadeCanvasGroup(rerollBtnGroup, 0, 1, 0.4f));
        }

        IEnumerator AnimateSlotDraw(int index, GameItem finalItem, int finalCost)
        {
            CanvasGroup cg = drawnCanvasGroups[index];
            TextMeshProUGUI letterText = drawnSlots[index]
                .transform.Find("Inner/Icon/Letter")
                .GetComponent<TextMeshProUGUI>();

            float cycleDuration = 0.3f;
            float elapsed = 0f;
            float cycleSpeed = 0.05f;
            float timer = 0f;
            int itemIdx = 0;

            while (elapsed < cycleDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                timer += Time.unscaledDeltaTime;

                float progress = elapsed / cycleDuration;
                float currentSpeed = Mathf.Lerp(cycleSpeed, 0.15f, progress * progress);

                if (timer >= currentSpeed)
                {
                    timer = 0f;
                    GameItem displayItem = allItems[itemIdx % allItems.Count];
                    letterText.text = displayItem.iconLetter;
                    drawnBorders[index].color = displayItem.GetTierColor() * 0.5f;
                    drawnIcons[index].color = displayItem.GetTierColor() * 0.3f;
                    cg.alpha = Mathf.Lerp(0.4f, 0.8f, progress);
                    itemIdx++;
                }
                yield return null;
            }

            cg.alpha = 1f;
            letterText.text = finalItem.iconLetter;
            drawnBorders[index].color = finalItem.GetTierColor();
            drawnIcons[index].color = finalItem.GetTierColor() * 0.3f;
            drawnNames[index].text = finalItem.name;
            drawnDescs[index].text = finalItem.description;

            if (finalCost == 0)
                drawnCosts[index].text = "<color=#00FF00>FREE</color>";
            else
                drawnCosts[index].text = $"{finalCost} BATT";

            yield return StartCoroutine(FlashSlot(index, finalItem.GetTierColor()));
        }

        IEnumerator FlashSlot(int index, Color color)
        {
            Image border = drawnBorders[index];
            Color bright = color * 1.5f;
            bright.a = 1f;

            for (int i = 0; i < 3; i++)
            {
                border.color = bright;
                yield return new WaitForSecondsRealtime(0.04f);
                border.color = color;
                yield return new WaitForSecondsRealtime(0.04f);
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  Purchase / Button Handlers
        // ─────────────────────────────────────────────────────────────────

        void TryPurchaseSlot(int index)
        {
            if (!slotRevealed[index] || slotPurchased[index])
                return;

            bool isFreeSlot = (index == 3 && baseShopCosts[index] == 0);
            if (isFreeSlot && purchaseCount > 0)
                return;
            // ----------------------

            int cost = currentShopCosts[index];
            if (player == null || player.BatteryCurrency < cost)
                return;

            player.SpendBatteryCurrency(cost);
            slotPurchased[index] = true;
            purchaseCount++;

            // --- NEW: Lock the Reroll Button ---
            if (rerollButton.activeSelf)
            {
                rerollButton.GetComponent<Button>().interactable = false;
                rerollBtnGroup.alpha = 0.3f; // Dim the button to show it's locked
            }
            // -----------------------------------

            ItemEffectApplier.Apply(currentShopItems[index], player);

            if (!currentShopItems[index].isRepeatable)
                ItemDatabase.purchasedMutations.Add(currentShopItems[index].id);

            // Double prices for paid items
            for (int i = 0; i < activeSlots; i++)
            {
                if (!slotPurchased[i] && baseShopCosts[i] > 0)
                {
                    currentShopCosts[i] = baseShopCosts[i] * (int)Mathf.Pow(2, purchaseCount);
                }
            }

            RefreshShopUI();
        }

        void OnContinueClicked()
        {
            if (countdownCoroutine != null)
                StopCoroutine(countdownCoroutine);
            countdownCoroutine = null;
            HidePanel();
        }

        void OnRerollClicked()
        {
            // --- NEW: Guard against purchaseCount ---
            if (!lotteryComplete || hasChosenItem || purchaseCount > 0)
                return;
            // ----------------------------------------

            if (player == null || player.BatteryCurrency < rerollCost)
                return;

            if (countdownCoroutine != null)
                StopCoroutine(countdownCoroutine);
            countdownCoroutine = null;

            player.SpendBatteryCurrency(rerollCost);
            lotteryCoroutine = StartCoroutine(RunLottery());
        }

        IEnumerator AutoContinueCountdown()
        {
            float remaining = 0.6f;
            while (remaining > 0f)
            {
                if (continueBtnText != null)
                    continueBtnText.text = $"CONTINUE ({remaining:F2}s)";
                yield return null;
                remaining -= Time.unscaledDeltaTime;
            }
            if (continueBtnText != null)
                continueBtnText.text = "CONTINUE";
            countdownCoroutine = null;
            HidePanel();
        }

        // ─────────────────────────────────────────────────────────────────
        //  Shop Refresh / Display
        // ─────────────────────────────────────────────────────────────────

        void RefreshShopUI()
        {
            if (batteryDisplayText != null && player != null)
                batteryDisplayText.text = $"Batteries: {player.BatteryCurrency}";

            for (int i = 0; i < activeSlots; i++)
            {
                // Check if the player missed their chance for the free item
                bool isFreeSlot = (i == 3 && baseShopCosts[i] == 0);
                bool missedFreebie = isFreeSlot && purchaseCount > 0 && !slotPurchased[i];

                if (slotPurchased[i])
                {
                    drawnCanvasGroups[i].alpha = 0.3f;
                    drawnBgs[i].color = PURCHASED_BG;
                    drawnCosts[i].text = "<color=#00FF00>ACQUIRED</color>";
                }
                else if (missedFreebie)
                {
                    // --- NEW LOCKED VISUALS ---
                    drawnCanvasGroups[i].alpha = 0.2f;
                    drawnBgs[i].color = new Color(0.05f, 0.05f, 0.05f, 0.8f); // Dim dark background
                    drawnCanvasGroups[i].interactable = false;
                    drawnCosts[i].text = "<color=#FF4444>LOCKED</color>";
                    // --------------------------
                }
                else
                {
                    bool canAfford = player.BatteryCurrency >= currentShopCosts[i];
                    drawnCanvasGroups[i].alpha = canAfford ? 1f : 0.6f;
                    drawnCanvasGroups[i].interactable = canAfford;
                    UpdateSlotCostText(i);
                }
            }
        }

        void UpdateSlotCostText(int index)
        {
            int cost = currentShopCosts[index];
            if (cost == 0)
            {
                drawnCosts[index].text = "<color=#00FF00>FREE</color>";
            }
            else
            {
                bool canAfford = player != null && player.BatteryCurrency >= cost;
                string colorHex = canAfford ? "#FFFFFF" : "#FF4444";
                drawnCosts[index].text = $"<color={colorHex}>{cost} BATT</color>";
            }
        }

        void RefreshBatteryDisplay()
        {
            if (player != null && batteryDisplayText != null)
                batteryDisplayText.text = $"Batteries: {player.BatteryCurrency}";
        }

        IEnumerator PurchaseFlash(int index)
        {
            Image bg = drawnBgs[index];
            Color flash = new Color(0.3f, 0.8f, 0.3f, 0.8f);
            bg.color = flash;
            yield return new WaitForSecondsRealtime(0.15f);
            bg.color = PURCHASED_BG;
        }

        void ApplyItemEffect(GameItem item)
        {
            ItemEffectApplier.Apply(item, player);
        }

        // ─────────────────────────────────────────────────────────────────
        //  Hover Logic (LateUpdate)
        // ─────────────────────────────────────────────────────────────────

        private Vector2 GetMouseScreenPosition()
        {
            if (Mouse.current != null)
                return Mouse.current.position.ReadValue();
            return Vector2.zero;
        }

        void LateUpdate()
        {
            if (!panelOpen)
                return;

            Vector2 mousePos = GetMouseScreenPosition();

            for (int i = 0; i < activeSlots; i++)
            {
                if (!slotRevealed[i] || slotPurchased[i] || hasChosenItem)
                    continue;

                RectTransform rect = drawnSlots[i].GetComponent<RectTransform>();
                bool isHovered = RectTransformUtility.RectangleContainsScreenPoint(
                    rect,
                    mousePos,
                    panelCanvas.worldCamera
                );
                Image bg = drawnBgs[i];

                if (isHovered && currentShopItems[i] != null)
                {
                    Color hoverColor = currentShopItems[i].GetTierGlow();
                    hoverColor.a = 0.3f;
                    bg.color = Color.Lerp(bg.color, hoverColor, Time.unscaledDeltaTime * 8f);
                }
                else
                {
                    bg.color = Color.Lerp(bg.color, BG_PANEL, Time.unscaledDeltaTime * 6f);
                }
            }

            UpdateActionBtnHover(continueButton, mousePos);
            if (rerollButton.activeSelf && rerollButton.GetComponent<Button>().interactable)
                UpdateActionBtnHover(rerollButton, mousePos);
        }

        void UpdateActionBtnHover(GameObject btnObj, Vector2 mousePos)
        {
            if (!btnObj.activeSelf)
                return;

            RectTransform rect = btnObj.GetComponent<RectTransform>();
            bool hovered = RectTransformUtility.RectangleContainsScreenPoint(
                rect,
                mousePos,
                panelCanvas.worldCamera
            );
            Image bg = btnObj.GetComponent<Image>();

            Color targetColor = hovered
                ? new Color(0.25f, 0.2f, 0.06f, 0.95f)
                : new Color(0.15f, 0.12f, 0.04f, 0.95f);
            bg.color = Color.Lerp(bg.color, targetColor, Time.unscaledDeltaTime * 8f);
        }

        // ─────────────────────────────────────────────────────────────────
        //  Fade Utilities
        // ─────────────────────────────────────────────────────────────────

        IEnumerator FadeIn()
        {
            float elapsed = 0f;
            float duration = 0.5f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                panelCanvasGroup.alpha = Mathf.Lerp(0, 1, elapsed / duration);
                yield return null;
            }
            panelCanvasGroup.alpha = 1f;
        }

        IEnumerator FadeOutAndClose()
        {
            float elapsed = 0f;
            float duration = 0.35f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                panelCanvasGroup.alpha = Mathf.Lerp(1, 0, elapsed / duration);
                yield return null;
            }
            panelCanvasGroup.alpha = 0f;
            panelRoot.SetActive(false);

            Time.timeScale = 1f;

            if (player != null)
                player.SetFreezeWeapon(false);
            if (waveSpawner != null)
                waveSpawner.OnInterWavePanelClosed();
        }

        IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float duration)
        {
            float elapsed = 0f;
            cg.alpha = from;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                cg.alpha = Mathf.Lerp(from, to, elapsed / duration);
                yield return null;
            }
            cg.alpha = to;
        }
    }
}
