using UnityEngine;

namespace Prototype4.Items
{
    [System.Serializable]
    public class GameItem
    {
        public string id;
        public string name;
        public string description;
        public int tier; // 1 = best (purple), 2 = mid (yellow), 3 = worst (blue)
        public string iconLetter;
        public bool isRepeatable;

        public GameItem(
            string id,
            string name,
            string description,
            int tier,
            string iconLetter,
            bool isRepeatable = true
        )
        {
            this.id = id;
            this.name = name;
            this.description = description;
            this.tier = tier;
            this.iconLetter = iconLetter;
            this.isRepeatable = isRepeatable;
        }

        public Color GetTierColor()
        {
            switch (tier)
            {
                case 1:
                    return new Color(0.6f, 0.2f, 0.9f, 1f);
                case 2:
                    return new Color(0.95f, 0.75f, 0.1f, 1f);
                case 3:
                    return new Color(0.2f, 0.5f, 0.95f, 1f);
                default:
                    return Color.white;
            }
        }

        public Color GetTierGlow()
        {
            switch (tier)
            {
                case 1:
                    return new Color(0.7f, 0.3f, 1f, 0.4f);
                case 2:
                    return new Color(1f, 0.85f, 0.2f, 0.3f);
                case 3:
                    return new Color(0.3f, 0.6f, 1f, 0.25f);
                default:
                    return Color.clear;
            }
        }
    }
}
