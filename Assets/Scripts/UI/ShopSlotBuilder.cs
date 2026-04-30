using System;
using Prototype4.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Prototype4.UI
{
    /// <summary>
    /// Static helper that constructs individual shop-slot and action-button
    /// GameObjects for the inter-wave shop panel.  Keeps all layout / style
    /// constants co-located so InterWavePanelManager only deals with logic.
    /// </summary>
    public static class ShopSlotBuilder
    {
        // ── Slot colours ────────────────────────────────────────────────
        private static readonly Color SLOT_BORDER = new Color(0.2f, 0.2f, 0.25f, 0.5f);
        private static readonly Color SLOT_BG = new Color(0.04f, 0.04f, 0.1f, 0.92f);
        private static readonly Color ICON_BG = new Color(0.1f, 0.1f, 0.15f, 0.8f);
        private static readonly Color TEXT_DIM = new Color(0.5f, 0.48f, 0.42f, 1f);

        // ── Button colours ──────────────────────────────────────────────
        private static readonly Color BTN_BG = new Color(0.15f, 0.12f, 0.04f, 0.95f);
        private static readonly Color BTN_INNER_BG = new Color(0.1f, 0.08f, 0.02f, 0.95f);

        // ─────────────────────────────────────────────────────────────────
        //  BuildSlot — one shop card with icon, name, desc, cost, button
        // ─────────────────────────────────────────────────────────────────
        public static void BuildSlot(
            GameObject parent,
            int index,
            out Image border,
            out Image bg,
            out Image icon,
            out TextMeshProUGUI nameText,
            out TextMeshProUGUI descText,
            out TextMeshProUGUI costText,
            out CanvasGroup canvasGroup,
            Action<int> onPurchase
        )
        {
            // Root slot object
            GameObject slot = UIHelper.CreateChild(parent, $"ShopSlot_{index}");
            slot.AddComponent<RectTransform>();

            border = slot.AddComponent<Image>();
            border.color = SLOT_BORDER;

            // Inner background
            GameObject inner = UIHelper.CreateChild(slot, "Inner");
            RectTransform innerRect = inner.AddComponent<RectTransform>();
            StretchFill(innerRect);
            innerRect.offsetMin = new Vector2(3, 3);
            innerRect.offsetMax = new Vector2(-3, -3);
            bg = inner.AddComponent<Image>();
            bg.color = SLOT_BG;

            // Icon area
            GameObject iconObj = UIHelper.CreateChild(inner, "Icon");
            RectTransform iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.1f, 0.45f);
            iconRect.anchorMax = new Vector2(0.9f, 0.95f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            icon = iconObj.AddComponent<Image>();
            icon.color = ICON_BG;

            // Question-mark letter inside icon
            GameObject letterObj = UIHelper.CreateChild(iconObj, "Letter");
            RectTransform letterRect = letterObj.AddComponent<RectTransform>();
            StretchFill(letterRect);
            TextMeshProUGUI letterTmp = letterObj.AddComponent<TextMeshProUGUI>();
            letterTmp.text = "?";
            letterTmp.fontSize = 88;
            letterTmp.color = TEXT_DIM;
            letterTmp.alignment = TextAlignmentOptions.Center;
            letterTmp.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(letterTmp);

            // Name label
            GameObject nameObj = UIHelper.CreateChild(inner, "Name");
            RectTransform nameRect = nameObj.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 0.3f);
            nameRect.anchorMax = new Vector2(1, 0.45f);
            nameRect.offsetMin = new Vector2(4, 0);
            nameRect.offsetMax = new Vector2(-4, 0);
            nameText = nameObj.AddComponent<TextMeshProUGUI>();
            nameText.text = "";
            nameText.fontSize = 31;
            nameText.color = UIHelper.TEXT_LIGHT;
            nameText.alignment = TextAlignmentOptions.Center;
            nameText.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(nameText);

            // Description label
            GameObject descObj = UIHelper.CreateChild(inner, "Desc");
            RectTransform descRect = descObj.AddComponent<RectTransform>();
            descRect.anchorMin = new Vector2(0, 0.15f);
            descRect.anchorMax = new Vector2(1, 0.3f);
            descRect.offsetMin = new Vector2(4, 0);
            descRect.offsetMax = new Vector2(-4, 0);
            descText = descObj.AddComponent<TextMeshProUGUI>();
            descText.text = "";
            descText.fontSize = 22;
            descText.color = TEXT_DIM;
            descText.alignment = TextAlignmentOptions.Center;
            UIHelper.ApplyCrispText(descText);

            // Cost label
            GameObject costObj = UIHelper.CreateChild(inner, "Cost");
            RectTransform costRect = costObj.AddComponent<RectTransform>();
            costRect.anchorMin = new Vector2(0, 0.02f);
            costRect.anchorMax = new Vector2(1, 0.15f);
            costRect.offsetMin = Vector2.zero;
            costRect.offsetMax = Vector2.zero;
            costText = costObj.AddComponent<TextMeshProUGUI>();
            costText.text = "";
            costText.fontSize = 29;
            costText.color = UIHelper.GOLD;
            costText.alignment = TextAlignmentOptions.Center;
            costText.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(costText);

            // CanvasGroup for fade / interactable control
            canvasGroup = slot.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0.3f;

            // Purchase button
            Button btn = slot.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            int captured = index;
            btn.onClick.AddListener(() => onPurchase?.Invoke(captured));
        }

        // ─────────────────────────────────────────────────────────────────
        //  CreateStyledButton — a bordered action button (Continue / Reroll)
        // ─────────────────────────────────────────────────────────────────
        public static GameObject CreateStyledButton(
            GameObject parent,
            string name,
            string text,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color textColor
        )
        {
            GameObject btnObj = UIHelper.CreateChild(parent, name);
            RectTransform btnRect = btnObj.AddComponent<RectTransform>();
            btnRect.anchorMin = anchorMin;
            btnRect.anchorMax = anchorMax;
            btnRect.offsetMin = Vector2.zero;
            btnRect.offsetMax = Vector2.zero;

            Image btnBg = btnObj.AddComponent<Image>();
            btnBg.color = BTN_BG;

            btnObj.AddComponent<CanvasGroup>();

            // Border frame
            GameObject borderObj = UIHelper.CreateChild(btnObj, "Border");
            RectTransform borderRect = borderObj.AddComponent<RectTransform>();
            StretchFill(borderRect);
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.color = textColor * 0.5f;

            // Inner fill
            GameObject inner = UIHelper.CreateChild(borderObj, "Inner");
            RectTransform innerRect = inner.AddComponent<RectTransform>();
            StretchFill(innerRect);
            innerRect.offsetMin = new Vector2(2, 2);
            innerRect.offsetMax = new Vector2(-2, -2);
            Image innerImg = inner.AddComponent<Image>();
            innerImg.color = BTN_INNER_BG;

            // Label
            GameObject textObj = UIHelper.CreateChild(inner, "Text");
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            StretchFill(textRect);
            TextMeshProUGUI txtTmp = textObj.AddComponent<TextMeshProUGUI>();
            txtTmp.text = text;
            txtTmp.fontSize = 35;
            txtTmp.color = textColor;
            txtTmp.alignment = TextAlignmentOptions.Center;
            txtTmp.fontStyle = FontStyles.Bold;
            UIHelper.ApplyCrispText(txtTmp);

            btnObj.AddComponent<Button>().transition = Selectable.Transition.None;
            return btnObj;
        }

        // ─────────────────────────────────────────────────────────────────
        //  StretchFill — anchors a RectTransform to fill its parent
        // ─────────────────────────────────────────────────────────────────
        public static void StretchFill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
