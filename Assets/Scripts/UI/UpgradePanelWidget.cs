using System.Collections.Generic;
using Prototype4.Core;
using Prototype4.Items;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Prototype4.UI
{
    public class UpgradePanelWidget : MonoBehaviour
    {
        private const float PANEL_WIDTH = 350f;

        private const float RECT_INSET = 10f;
        private const float TEXT_MARGIN = 10f;
        private const float LETTER_COL_WIDTH = 35f;
        private const float LETTER_NAME_GAP = 10f;
        private const float VALUE_COL_WIDTH = 69f;

        private const float TITLE_TOP_PAD = 5f;
        private const float TITLE_TEXT_H = 28f;
        private const float TITLE_BOTTOM_PAD = 10f;
        private const float CONTENT_GAP = 3f;
        private const float CONTENT_START = TITLE_TOP_PAD + TITLE_TEXT_H + CONTENT_GAP;
        private const float COLLAPSED_HEIGHT = TITLE_TOP_PAD + TITLE_TEXT_H + TITLE_BOTTOM_PAD;
        private const float ROW_HEIGHT = 28f;
        private const float BOTTOM_PAD = 8f;
        private const int MAX_ROWS = 10;

        private const int FONT_SIZE = 25;

        private RectTransform panelRect;
        private GameObject contentObj;
        private TextMeshProUGUI hintText;
        private TextMeshProUGUI emptyHintText;
        private bool expanded = true;
        private int activeRowCount;

        private readonly GameObject[] rows = new GameObject[MAX_ROWS];
        private readonly TextMeshProUGUI[] rowLetters = new TextMeshProUGUI[MAX_ROWS];
        private readonly TextMeshProUGUI[] rowNames = new TextMeshProUGUI[MAX_ROWS];
        private readonly TextMeshProUGUI[] rowValues = new TextMeshProUGUI[MAX_ROWS];

        public void Initialize(Canvas canvas)
        {
            CreatePanel(canvas.gameObject);
            Refresh();
        }

        void OnEnable()
        {
            GameEvents.OnItemCollected += HandleItemCollected;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        void OnDisable()
        {
            GameEvents.OnItemCollected -= HandleItemCollected;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
                ToggleExpand();
        }

        private void HandleItemCollected(GameItem item)
        {
            Refresh();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // reload triggered by PauseManager.Restart() that reload the active scene
            // so the panel reflects the new run's state
            Refresh();
        }

        private void CreatePanel(GameObject canvasObj)
        {
            GameObject panelObj = UIHelper.CreateChild(canvasObj, "UpgradePanel");
            panelRect = panelObj.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1, 1);
            panelRect.anchorMax = new Vector2(1, 1);
            panelRect.pivot = new Vector2(1, 1);
            panelRect.anchoredPosition = new Vector2(-10, -420);
            panelRect.sizeDelta = new Vector2(PANEL_WIDTH, COLLAPSED_HEIGHT);

            Image panelBg = panelObj.AddComponent<Image>();
            panelBg.color = new Color(0.02f, 0.02f, 0.06f, 0.8f);

            float bw = 2f;
            CreateBorderEdge(
                panelObj,
                "BorderTop",
                new Vector2(0, 1),
                new Vector2(1, 1),
                new Vector2(0.5f, 1),
                new Vector2(0, bw)
            );
            CreateBorderEdge(
                panelObj,
                "BorderBot",
                new Vector2(0, 0),
                new Vector2(1, 0),
                new Vector2(0.5f, 0),
                new Vector2(0, bw)
            );
            CreateBorderEdge(
                panelObj,
                "BorderL",
                new Vector2(0, 0),
                new Vector2(0, 1),
                new Vector2(0, 0.5f),
                new Vector2(bw, 0)
            );
            CreateBorderEdge(
                panelObj,
                "BorderR",
                new Vector2(1, 0),
                new Vector2(1, 1),
                new Vector2(1, 0.5f),
                new Vector2(bw, 0)
            );

            GameObject titleObj = UIHelper.CreateChild(panelObj, "Title");
            RectTransform titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 1);
            titleRect.anchorMax = new Vector2(1, 1);
            titleRect.pivot = new Vector2(0.5f, 1);
            titleRect.anchoredPosition = new Vector2(0, -TITLE_TOP_PAD);
            titleRect.sizeDelta = new Vector2(-RECT_INSET * 2f, TITLE_TEXT_H);

            TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "UPGRADES";
            titleTmp.fontSize = FONT_SIZE;
            titleTmp.color = new Color(0.78f, 0.63f, 0.2f, 0.7f);
            titleTmp.alignment = TextAlignmentOptions.TopLeft;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.margin = new Vector4(TEXT_MARGIN, 0, 0, 0);

            GameObject hintObj = UIHelper.CreateChild(panelObj, "Hint");
            RectTransform hintRect = hintObj.AddComponent<RectTransform>();
            hintRect.anchorMin = new Vector2(0, 1);
            hintRect.anchorMax = new Vector2(1, 1);
            hintRect.pivot = new Vector2(0.5f, 1);
            hintRect.anchoredPosition = new Vector2(0, -TITLE_TOP_PAD);
            hintRect.sizeDelta = new Vector2(-RECT_INSET * 2f, TITLE_TEXT_H);

            hintText = hintObj.AddComponent<TextMeshProUGUI>();
            hintText.text = "[TAB] v";
            hintText.fontSize = FONT_SIZE;
            hintText.color = new Color(0.5f, 0.5f, 0.55f, 0.5f);
            hintText.alignment = TextAlignmentOptions.TopRight;
            hintText.fontStyle = FontStyles.Bold;
            hintText.margin = new Vector4(0, 0, TEXT_MARGIN, 0);

            contentObj = UIHelper.CreateChild(panelObj, "Content");
            RectTransform contentRect = contentObj.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(0.5f, 1);
            contentRect.anchoredPosition = new Vector2(0, -CONTENT_START);
            contentRect.sizeDelta = new Vector2(0, MAX_ROWS * ROW_HEIGHT);

            GameObject emptyObj = UIHelper.CreateChild(contentObj, "EmptyHint");
            RectTransform emptyRect = emptyObj.AddComponent<RectTransform>();
            emptyRect.anchorMin = new Vector2(0, 1);
            emptyRect.anchorMax = new Vector2(1, 1);
            emptyRect.pivot = new Vector2(0.5f, 1);
            emptyRect.anchoredPosition = Vector2.zero;
            emptyRect.sizeDelta = new Vector2(-RECT_INSET * 2f, ROW_HEIGHT);

            emptyHintText = emptyObj.AddComponent<TextMeshProUGUI>();
            emptyHintText.text = "No upgrades yet";
            emptyHintText.fontSize = FONT_SIZE;
            emptyHintText.fontStyle = FontStyles.Italic;
            emptyHintText.color = new Color(0.5f, 0.5f, 0.55f, 0.4f);
            emptyHintText.alignment = TextAlignmentOptions.Center;

            for (int i = 0; i < MAX_ROWS; i++)
            {
                CreateRow(contentObj, i);
                rows[i].SetActive(false);
            }
        }

        private void CreateRow(GameObject parent, int index)
        {
            float yPos = -index * ROW_HEIGHT;

            GameObject rowObj = UIHelper.CreateChild(parent, $"Row_{index}");
            RectTransform rowRect = rowObj.AddComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0, 1);
            rowRect.anchorMax = new Vector2(1, 1);
            rowRect.pivot = new Vector2(0.5f, 1);
            rowRect.anchoredPosition = new Vector2(0, yPos);
            rowRect.sizeDelta = new Vector2(0, ROW_HEIGHT);
            rows[index] = rowObj;

            float letterLeft = RECT_INSET + TEXT_MARGIN;
            GameObject letterObj = UIHelper.CreateChild(rowObj, "Letter");
            RectTransform letterRect = letterObj.AddComponent<RectTransform>();
            letterRect.anchorMin = new Vector2(0, 0);
            letterRect.anchorMax = new Vector2(0, 1);
            letterRect.offsetMin = new Vector2(letterLeft, 0);
            letterRect.offsetMax = new Vector2(letterLeft + LETTER_COL_WIDTH, 0);

            rowLetters[index] = letterObj.AddComponent<TextMeshProUGUI>();
            rowLetters[index].fontSize = FONT_SIZE;
            rowLetters[index].alignment = TextAlignmentOptions.Left;
            rowLetters[index].fontStyle = FontStyles.Bold;
            rowLetters[index].textWrappingMode = TextWrappingModes.NoWrap;

            float nameLeft = RECT_INSET + TEXT_MARGIN + LETTER_COL_WIDTH + LETTER_NAME_GAP;
            float nameRight = RECT_INSET + VALUE_COL_WIDTH;
            GameObject nameObj = UIHelper.CreateChild(rowObj, "Name");
            RectTransform nameRect = nameObj.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 0);
            nameRect.anchorMax = new Vector2(1, 1);
            nameRect.offsetMin = new Vector2(nameLeft, 0);
            nameRect.offsetMax = new Vector2(-nameRight, 0);

            rowNames[index] = nameObj.AddComponent<TextMeshProUGUI>();
            rowNames[index].fontSize = FONT_SIZE;
            rowNames[index].color = UIHelper.TEXT_LIGHT;
            rowNames[index].alignment = TextAlignmentOptions.Left;
            rowNames[index].fontStyle = FontStyles.Bold;
            rowNames[index].textWrappingMode = TextWrappingModes.NoWrap;

            GameObject valueObj = UIHelper.CreateChild(rowObj, "Value");
            RectTransform valueRect = valueObj.AddComponent<RectTransform>();
            valueRect.anchorMin = new Vector2(1, 0);
            valueRect.anchorMax = new Vector2(1, 1);
            valueRect.pivot = new Vector2(1, 0.5f);
            valueRect.anchoredPosition = new Vector2(-RECT_INSET, 0);
            valueRect.sizeDelta = new Vector2(VALUE_COL_WIDTH, 0);

            rowValues[index] = valueObj.AddComponent<TextMeshProUGUI>();
            rowValues[index].fontSize = FONT_SIZE;
            rowValues[index].alignment = TextAlignmentOptions.Right;
            rowValues[index].fontStyle = FontStyles.Bold;
            rowValues[index].textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void ToggleExpand()
        {
            expanded = !expanded;
            contentObj.SetActive(expanded);
            hintText.text = expanded ? "[TAB] v" : "[TAB] >";
            ResizePanel();
        }

        private void Refresh()
        {
            if (contentObj == null)
                return;

            List<GameItem> allItems = ItemDatabase.GetAllItems();
            List<(GameItem item, int count)> collected = new List<(GameItem, int)>();

            foreach (GameItem item in allItems)
            {
                int count = ItemEffectApplier.GetCollectedCount(item.id);
                if (count > 0)
                    collected.Add((item, count));
            }

            collected.Sort(
                (a, b) =>
                {
                    int ra = a.item.isRepeatable ? 1 : 0;
                    int rb = b.item.isRepeatable ? 1 : 0;
                    if (ra != rb)
                        return ra.CompareTo(rb);
                    return a.item.tier.CompareTo(b.item.tier);
                }
            );

            activeRowCount = Mathf.Min(collected.Count, MAX_ROWS);

            for (int i = 0; i < MAX_ROWS; i++)
            {
                if (i < activeRowCount)
                {
                    var (item, count) = collected[i];
                    rows[i].SetActive(true);

                    Color tierColor = item.GetTierColor();
                    rowLetters[i].text = item.iconLetter;
                    rowLetters[i].color = tierColor;
                    rowNames[i].text = item.name;
                    rowNames[i].color = UIHelper.TEXT_LIGHT;

                    if (item.isRepeatable)
                    {
                        rowValues[i].text = $"x{count}";
                        rowValues[i].color = Color.white;
                    }
                    else
                    {
                        rowValues[i].text = "ON";
                        rowValues[i].color = new Color(0.3f, 0.9f, 0.4f);
                    }
                }
                else
                {
                    rows[i].SetActive(false);
                }
            }

            emptyHintText.gameObject.SetActive(activeRowCount == 0);
            ResizePanel();
        }

        private void ResizePanel()
        {
            if (!expanded)
            {
                panelRect.sizeDelta = new Vector2(PANEL_WIDTH, COLLAPSED_HEIGHT);
                return;
            }

            float contentHeight =
                activeRowCount > 0
                    ? activeRowCount * ROW_HEIGHT + BOTTOM_PAD
                    : ROW_HEIGHT + BOTTOM_PAD;
            panelRect.sizeDelta = new Vector2(PANEL_WIDTH, CONTENT_START + contentHeight);
        }

        private static void CreateBorderEdge(
            GameObject parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 sizeDelta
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
            img.color = new Color(0.78f, 0.63f, 0.2f, 0.7f);
        }
    }
}
