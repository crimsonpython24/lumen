using System.Collections.Generic;
using Prototype4.Player;
using Prototype4.World;
using UnityEngine;

namespace Prototype4.Items
{
    public class ChestPickup : MonoBehaviour
    {
        public enum RewardType
        {
            Currency,
            Powerup,
            Item,
        }

        [HideInInspector]
        public int spawnWave;

        [HideInInspector]
        public bool isExpiring;
        private SpriteRenderer bodyRenderer;

        private string lastRewardText;
        private Color lastRewardColor;

        void Start()
        {
            CreateVisual();
        }

        void CreateVisual()
        {
            GameObject shadowObj = new GameObject("Shadow");
            shadowObj.transform.SetParent(transform, false);
            shadowObj.transform.localPosition = new Vector3(0f, -0.18f, 0f);
            SpriteRenderer shadowSr = shadowObj.AddComponent<SpriteRenderer>();
            shadowSr.sprite = CreateShadowSprite();
            shadowSr.color = new Color(0f, 0f, 0f, 0.25f);
            shadowSr.sortingOrder = 4;
            shadowObj.transform.localScale = Vector3.one * ChestConstants.CHEST_VISUAL_SIZE;

            GameObject bodyObj = new GameObject("Body");
            bodyObj.transform.SetParent(transform, false);
            bodyRenderer = bodyObj.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = CreateChestSprite();
            bodyRenderer.color = Color.white;
            bodyRenderer.sortingOrder = 5;
            bodyObj.transform.localScale = Vector3.one * ChestConstants.CHEST_VISUAL_SIZE;

            Shader litShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (litShader != null)
                bodyRenderer.material = new Material(litShader);

            CircleCollider2D col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = ChestConstants.PICKUP_RANGE;
            col.isTrigger = true;
        }

        Sprite CreateShadowSprite()
        {
            int w = 14,
                h = 4;
            Texture2D tex = new Texture2D(w, h);
            tex.filterMode = FilterMode.Point;

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, Color.clear);

            for (int y = 1; y < h - 1; y++)
            for (int x = 1; x < w - 1; x++)
                tex.SetPixel(x, y, Color.white);
            for (int x = 2; x < w - 2; x++)
            {
                tex.SetPixel(x, 0, Color.white);
                tex.SetPixel(x, h - 1, Color.white);
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        Sprite CreateChestSprite()
        {
            int w = 16,
                h = 14;
            Texture2D tex = new Texture2D(w, h);
            tex.filterMode = FilterMode.Point;

            Color outline = new Color(0.12f, 0.08f, 0.04f);
            Color wood = isExpiring
                ? new Color(0.45f, 0.30f, 0.42f)
                : new Color(0.55f, 0.35f, 0.15f);
            Color woodDark = isExpiring
                ? new Color(0.32f, 0.20f, 0.32f)
                : new Color(0.40f, 0.25f, 0.10f);
            Color woodLid = isExpiring
                ? new Color(0.50f, 0.35f, 0.48f)
                : new Color(0.62f, 0.40f, 0.18f);
            Color metal = isExpiring
                ? new Color(0.55f, 0.30f, 0.70f)
                : new Color(0.75f, 0.65f, 0.20f);
            Color metalBright = isExpiring
                ? new Color(0.75f, 0.50f, 0.90f)
                : new Color(0.95f, 0.85f, 0.30f);

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, Color.clear);

            for (int x = 0; x < w; x++)
                tex.SetPixel(x, 0, outline);
            for (int y = 0; y <= 6; y++)
            {
                tex.SetPixel(0, y, outline);
                tex.SetPixel(w - 1, y, outline);
            }

            for (int y = 1; y <= 2; y++)
            for (int x = 1; x < w - 1; x++)
                tex.SetPixel(x, y, woodDark);

            for (int x = 1; x < w - 1; x++)
                tex.SetPixel(x, 3, metal);

            for (int y = 4; y <= 5; y++)
            for (int x = 1; x < w - 1; x++)
                tex.SetPixel(x, y, wood);

            for (int x = 1; x < w - 1; x++)
                tex.SetPixel(x, 6, metal);

            tex.SetPixel(w / 2 - 1, 5, metalBright);
            tex.SetPixel(w / 2, 5, metalBright);
            tex.SetPixel(w / 2 - 1, 6, metalBright);
            tex.SetPixel(w / 2, 6, metalBright);

            tex.SetPixel(1, 1, metalBright);
            tex.SetPixel(w - 2, 1, metalBright);
            tex.SetPixel(1, 5, metalBright);
            tex.SetPixel(w - 2, 5, metalBright);

            for (int x = 0; x < w; x++)
                tex.SetPixel(x, 7, metal);

            int[] insets = { 0, 0, 1, 2, 4 };
            for (int i = 0; i < 5; i++)
            {
                int y = 8 + i;
                int ins = insets[i];
                tex.SetPixel(ins, y, outline);
                tex.SetPixel(w - 1 - ins, y, outline);
                for (int x = ins + 1; x < w - 1 - ins; x++)
                    tex.SetPixel(x, y, woodLid);
                if (i > 0 && insets[i] > insets[i - 1])
                    for (int x = insets[i - 1]; x < insets[i]; x++)
                    {
                        tex.SetPixel(x, y, outline);
                        tex.SetPixel(w - 1 - x, y, outline);
                    }
            }

            for (int x = insets[4]; x <= w - 1 - insets[4]; x++)
                tex.SetPixel(x, 13, outline);

            for (int y = 8; y <= 12; y++)
            {
                tex.SetPixel(w / 2 - 1, y, metal);
                tex.SetPixel(w / 2, y, metal);
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        public void SetExpiring()
        {
            isExpiring = true;
            if (bodyRenderer != null)
                bodyRenderer.sprite = CreateChestSprite();
        }

        void OnDestroy()
        {
            if (ChestSpawner.Instance != null)
                ChestSpawner.Instance.RemoveChest(this);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
                return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null)
                return;

            RewardType reward = RollRewardType();
            ApplyReward(reward, player);

            player.PlayBatterySound();

            GameEvents.ChestAnnouncement(lastRewardText, lastRewardColor);

            Destroy(gameObject);
        }

        RewardType RollRewardType()
        {
            float total =
                ChestConstants.REWARD_WEIGHT_CURRENCY
                + ChestConstants.REWARD_WEIGHT_POWERUP
                + ChestConstants.REWARD_WEIGHT_ITEM;
            float roll = Random.value * total;

            if (roll < ChestConstants.REWARD_WEIGHT_CURRENCY)
                return RewardType.Currency;
            if (roll < ChestConstants.REWARD_WEIGHT_CURRENCY + ChestConstants.REWARD_WEIGHT_POWERUP)
                return RewardType.Powerup;
            return RewardType.Item;
        }

        void ApplyReward(RewardType type, PlayerController player)
        {
            switch (type)
            {
                case RewardType.Currency:
                    int amount = Random.Range(
                        ChestConstants.CURRENCY_REWARD_MIN,
                        ChestConstants.CURRENCY_REWARD_MAX + 1
                    );
                    player.AddBatteryCurrency(amount);
                    LogReward($"+{amount} BATTERIES", new Color(0.25f, 0.65f, 0.75f));
                    break;

                case RewardType.Powerup:
                    ApplyRandomPowerup(player);
                    break;

                case RewardType.Item:
                    ApplyRandomItem(player);
                    break;
            }
        }

        void ApplyRandomPowerup(PlayerController player)
        {
            int roll = Random.Range(0, 2);
            switch (roll)
            {
                case 0:
                    player.RestoreLight(ChestConstants.POWERUP_LIGHT_RESTORE);
                    LogReward(
                        $"+{ChestConstants.POWERUP_LIGHT_RESTORE:0} LIGHT",
                        new Color(0.75f, 0.75f, 0.4f)
                    );
                    break;
                case 1:
                    if (ChestSpawner.Instance != null)
                        ChestSpawner.Instance.ApplyTemporaryMagnetBoost(
                            ChestConstants.POWERUP_MAGNET_BOOST,
                            ChestConstants.POWERUP_MAGNET_DURATION
                        );
                    LogReward(
                        $"MAGNET BOOST ({ChestConstants.POWERUP_MAGNET_DURATION:0}s)",
                        new Color(0.6f, 0.45f, 0.75f)
                    );
                    break;
            }
        }

        void ApplyRandomItem(PlayerController player)
        {
            List<GameItem> items = ItemDatabase.GetByTier(3);
            if (items.Count == 0)
                items = ItemDatabase.GetAllItems();
            if (items.Count == 0)
            {
                int fallback = Random.Range(
                    ChestConstants.CURRENCY_REWARD_MIN,
                    ChestConstants.CURRENCY_REWARD_MAX + 1
                );
                player.AddBatteryCurrency(fallback);
                LogReward($"+{fallback} BATTERIES", new Color(0.25f, 0.65f, 0.75f));
                return;
            }

            GameItem item = items[Random.Range(0, items.Count)];
            ItemEffectApplier.Apply(item, player);

            if (!item.isRepeatable)
                ItemDatabase.purchasedMutations.Add(item.id);

            LogReward(item.name.ToUpper(), item.GetTierColor());
        }

        void LogReward(string text, Color color)
        {
            lastRewardText = text;
            lastRewardColor = color;
            GameEvents.ChestReward(text, color);
        }
    }
}
