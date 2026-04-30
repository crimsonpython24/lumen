using System.Collections.Generic;
using Prototype4.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Prototype4.UI
{
    /// <summary>
    /// Plain C# class (not a MonoBehaviour) that creates and manages the chest
    /// history log panel. Keeps the last <see cref="MAX_CHEST_HISTORY"/> rewards
    /// and refreshes the text entries whenever a new reward is added.
    /// </summary>
    public class ChestHistoryWidget
    {
        private const int MAX_CHEST_HISTORY = 7;

        private readonly TextMeshProUGUI[] historyEntryTexts = new TextMeshProUGUI[
            MAX_CHEST_HISTORY
        ];
        private readonly List<(string text, Color color)> chestRewardHistory =
            new List<(string, Color)>();

        public ChestHistoryWidget(GameObject canvasObj)
        {
            CreatePanel(canvasObj);
        }

        public void AddReward(string text, Color color)
        {
            chestRewardHistory.Add((text, color));
            if (chestRewardHistory.Count > MAX_CHEST_HISTORY)
                chestRewardHistory.RemoveAt(0);
            RefreshHistory();
        }

        private void CreatePanel(GameObject canvasObj)
        {
            GameObject panelObj = UIHelper.CreateChild(canvasObj, "ChestHistoryPanel");
            RectTransform panelRect = panelObj.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0, 1);
            panelRect.anchorMax = new Vector2(0, 1);
            panelRect.pivot = new Vector2(0, 1);
            panelRect.anchoredPosition = new Vector2(10, -100);
            panelRect.sizeDelta = new Vector2(344, 250);

            Image panelBg = panelObj.AddComponent<Image>();
            panelBg.color = new Color(0.02f, 0.02f, 0.06f, 0.8f);

            float borderW = 2f;
            CreateBorderEdge(
                panelObj,
                "BorderTop",
                new Vector2(0, 1),
                new Vector2(1, 1),
                new Vector2(0.5f, 1),
                new Vector2(0, borderW)
            );
            CreateBorderEdge(
                panelObj,
                "BorderBot",
                new Vector2(0, 0),
                new Vector2(1, 0),
                new Vector2(0.5f, 0),
                new Vector2(0, borderW)
            );
            CreateBorderEdge(
                panelObj,
                "BorderL",
                new Vector2(0, 0),
                new Vector2(0, 1),
                new Vector2(0, 0.5f),
                new Vector2(borderW, 0)
            );
            CreateBorderEdge(
                panelObj,
                "BorderR",
                new Vector2(1, 0),
                new Vector2(1, 1),
                new Vector2(1, 0.5f),
                new Vector2(borderW, 0)
            );

            GameObject titleObj = UIHelper.CreateChild(panelObj, "Title");
            RectTransform titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 1);
            titleRect.anchorMax = new Vector2(1, 1);
            titleRect.pivot = new Vector2(0.5f, 1);
            titleRect.anchoredPosition = new Vector2(0, -5);
            titleRect.sizeDelta = new Vector2(-20, 28);
            TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "CHEST LOG";
            titleTmp.fontSize = 28;
            titleTmp.color = new Color(0.78f, 0.63f, 0.2f, 0.7f);
            titleTmp.alignment = TextAlignmentOptions.TopLeft;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.margin = new Vector4(10, 0, 0, 0);

            for (int i = 0; i < MAX_CHEST_HISTORY; i++)
            {
                GameObject entryObj = UIHelper.CreateChild(panelObj, $"Entry_{i}");
                RectTransform entryRect = entryObj.AddComponent<RectTransform>();
                entryRect.anchorMin = new Vector2(0, 1);
                entryRect.anchorMax = new Vector2(1, 1);
                entryRect.pivot = new Vector2(0.5f, 1);
                entryRect.anchoredPosition = new Vector2(0, -35f - i * 28f);
                entryRect.sizeDelta = new Vector2(-20, 25);

                TextMeshProUGUI tmp = entryObj.AddComponent<TextMeshProUGUI>();
                tmp.text = "";
                tmp.fontSize = 25;
                tmp.color = Color.white;
                tmp.alignment = TextAlignmentOptions.TopLeft;
                tmp.fontStyle = FontStyles.Bold;
                tmp.margin = new Vector4(10, 0, 0, 0);

                historyEntryTexts[i] = tmp;
            }
        }

        private void RefreshHistory()
        {
            for (int i = 0; i < MAX_CHEST_HISTORY; i++)
            {
                if (historyEntryTexts[i] == null)
                    continue;

                int histIdx = chestRewardHistory.Count - 1 - i;
                if (histIdx >= 0)
                {
                    historyEntryTexts[i].text = chestRewardHistory[histIdx].text;
                    historyEntryTexts[i].color = chestRewardHistory[histIdx].color;
                }
                else
                {
                    historyEntryTexts[i].text = "";
                }
            }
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
