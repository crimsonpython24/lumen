using System;
using System.Collections.Generic;
using Prototype4.Combat;
using Prototype4.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Prototype4.Items
{
    public static class ItemEffectApplier
    {
        private static Dictionary<string, Action<PlayerController>> effectRegistry;
        private static readonly Dictionary<string, int> collectedCounts =
            new Dictionary<string, int>();

        private static Dictionary<string, Action<PlayerController>> Registry
        {
            get
            {
                if (effectRegistry == null)
                {
                    effectRegistry = new Dictionary<string, Action<PlayerController>>
                    {
                        ["spark_boost"] = p => p.AddLightCollection(0.5f),
                        ["quick_step"] = p => p.AddSpeed(1f),
                        ["magnet_pull"] = p => p.AddMagnetism(1.5f),
                        ["scavenger"] = p => p.AddBatteryDropChance(0.1f),
                        ["radiance"] = p => p.AddBaseLight(20f),
                        ["light_shield"] = p => p.ActivateShield(),
                        ["magnetic_shots"] = p => p.Gun.AddState(Bullet.BulletEffect.Magnetic),
                        ["shotgun"] = p => p.Gun.AddState(Bullet.BulletEffect.Shotgun),
                        ["penetrating"] = p => p.Gun.AddState(Bullet.BulletEffect.Penetrating),
                        ["massive_shots"] = p => p.Gun.AddState(Bullet.BulletEffect.Massive),
                    };
                }
                return effectRegistry;
            }
        }

        public static int GetCollectedCount(string itemId)
        {
            return collectedCounts.TryGetValue(itemId, out int count) ? count : 0;
        }

        public static void Apply(GameItem item, PlayerController player)
        {
            if (item == null || player == null)
                return;

            if (Registry.TryGetValue(item.id, out var effect))
                effect(player);

            collectedCounts.TryGetValue(item.id, out int current);
            collectedCounts[item.id] = current + 1;

            GameEvents.ItemCollected(item);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            effectRegistry = null;
            collectedCounts.Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            collectedCounts.Clear();
        }
    }
}
