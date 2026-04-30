using TMPro;
using UnityEngine;

namespace Prototype4.Core
{
    public static class UIHelper
    {
        public static readonly Color BG_DARK = new Color(0.01f, 0.01f, 0.04f, 0.94f);
        public static readonly Color GOLD = new Color(0.82f, 0.68f, 0.22f, 1f);
        public static readonly Color GOLD_DIM = new Color(0.6f, 0.5f, 0.15f, 0.6f);
        public static readonly Color TEXT_LIGHT = new Color(0.88f, 0.86f, 0.8f, 1f);

        private const float CRISP_SCALE = 4f;

        /// <summary>
        /// Renders TMP text at a higher font size then scales the transform down
        /// for crisp SDF rendering. Call after all TMP properties are configured.
        /// </summary>
        public static void ApplyCrispText(TextMeshProUGUI tmp)
        {
            tmp.fontSize *= CRISP_SCALE;
            if (tmp.enableAutoSizing)
            {
                tmp.fontSizeMin *= CRISP_SCALE;
                tmp.fontSizeMax *= CRISP_SCALE;
            }

            RectTransform rt = tmp.rectTransform;

            Vector2 anchorCenter = (rt.anchorMin + rt.anchorMax) * 0.5f;
            Vector2 halfSpan = (rt.anchorMax - rt.anchorMin) * 0.5f;
            rt.anchorMin = anchorCenter - halfSpan * CRISP_SCALE;
            rt.anchorMax = anchorCenter + halfSpan * CRISP_SCALE;

            rt.offsetMin *= CRISP_SCALE;
            rt.offsetMax *= CRISP_SCALE;

            float inv = 1f / CRISP_SCALE;
            rt.localScale = new Vector3(inv, inv, 1f);
        }

        public static GameObject CreateChild(GameObject parent, string name)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child;
        }
    }
}
