namespace Prototype4.Items
{
    public static class ChestConstants
    {
        // size of each grid cell (world units) used to divide the map
        public const float GRID_CELL_SIZE = 4f;

        // how aggressively chests avoid the player
        //    1 (linear, corrected) │ ~74.7%
        //    2 (quadratic)         │ ~85.7%
        //    3 (cubic)             │ ~90.5%
        public const float SPAWN_DISTANCE_POWER = 2f;

        // relative weights for each reward type
        public const float REWARD_WEIGHT_CURRENCY = 0.40f;
        public const float REWARD_WEIGHT_POWERUP = 0.30f;
        public const float REWARD_WEIGHT_ITEM = 0.30f;

        // currency reward: random battery count in [MIN, MAX]
        public const int CURRENCY_REWARD_MIN = 3;
        public const int CURRENCY_REWARD_MAX = 8;

        // powerup parameters
        public const float POWERUP_SPEED_BOOST = 2f;
        public const float POWERUP_SPEED_DURATION = 8f;
        public const float POWERUP_LIGHT_RESTORE = 30f;
        public const float POWERUP_MAGNET_BOOST = 3f;
        public const float POWERUP_MAGNET_DURATION = 10f;

        public const int BASE_SHOP_COST = 20;
        public const int SHOP_COST_SLOPE = 6;

        // to-fix for hitbox
        public const float PICKUP_RANGE = 0.5f;
        public const float CHEST_VISUAL_SIZE = 0.48f;
    }
}
