using System.Collections.Generic;

namespace Prototype4.Items
{
    public static class ItemDatabase
    {
        private static List<GameItem> allItems;

        // Persistent record of one-time items the player has bought
        public static HashSet<string> purchasedMutations = new HashSet<string>();

        public static List<GameItem> GetAllItems()
        {
            if (allItems == null)
            {
                allItems = new List<GameItem>
                {
                    // Stats upgrades (Repeatable = true by default)
                    new GameItem(
                        "spark_boost",
                        "Spark Boost",
                        "Increase Light Collection from Enemies",
                        3,
                        "S"
                    ),
                    new GameItem("quick_step", "Quick Step", "+1 Movement Speed", 3, "Q"),
                    new GameItem("magnet_pull", "Magnet Pull", "+1.5 Pickup Range", 3, "M"),
                    new GameItem("scavenger", "Scavenger", "+10% Battery Drop Rate", 3, "B"),
                    new GameItem("radiance", "Radiance", "+20 Light Capacity", 2, "R"),
                    new GameItem("light_shield", "Light Shield", "Blocks 1 Hit", 2, "D"),
                    // Weapon mutations (Repeatable explicitly set to false)
                    new GameItem("shotgun", "Shotgun", "Fire 3 Shots", 2, "S", false),
                    new GameItem(
                        "magnetic_shots",
                        "Magnetic Shots",
                        "Shots will track to targets",
                        2,
                        "M",
                        false
                    ),
                    new GameItem(
                        "penetrating",
                        "Penetrating",
                        "Shots will penetrate through targets",
                        2,
                        "P",
                        false
                    ),
                    new GameItem(
                        "massive_shots",
                        "Massive Shots",
                        "Shots will be enlarged",
                        1,
                        "M",
                        false
                    ),
                };
            }
            return allItems;
        }

        public static List<GameItem> GetByTier(int tier)
        {
            List<GameItem> result = new List<GameItem>();
            foreach (var item in GetAllItems())
            {
                // Only add the item to the drop pool if it hasn't been permanently purchased
                if (item.tier == tier && !purchasedMutations.Contains(item.id))
                {
                    result.Add(item);
                }
            }
            return result;
        }
    }
}
