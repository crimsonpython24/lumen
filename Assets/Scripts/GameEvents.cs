using System;
using Prototype4.Combat;
using Prototype4.Items;
using UnityEngine;

namespace Prototype4
{
    public static class GameEvents
    {
        public static event Action<Enemy> OnEnemyKilled;
        public static event Action OnShotFired;
        public static event Action<bool> OnShotResolved;
        public static event Action OnPlayerDied;
        public static event Action<ChestPickup, bool> OnChestSpawned;
        public static event Action<ChestPickup> OnChestRemoved;
        public static event Action<string, Color> OnChestReward;
        public static event Action<string, Color> OnChestAnnouncement;
        public static event Action<string, float> OnWaveAnnouncement;
        public static event Action OnMapRegenerated;
        public static event Action<GameItem> OnItemCollected;

        public static void EnemyKilled(Enemy enemy) => OnEnemyKilled?.Invoke(enemy);

        public static void ShotFired() => OnShotFired?.Invoke();

        public static void ShotResolved(bool hit) => OnShotResolved?.Invoke(hit);

        public static void PlayerDied() => OnPlayerDied?.Invoke();

        public static void ChestSpawned(ChestPickup chest, bool withFlash = true) =>
            OnChestSpawned?.Invoke(chest, withFlash);

        public static void ChestRemoved(ChestPickup chest) => OnChestRemoved?.Invoke(chest);

        public static void ChestReward(string text, Color color) =>
            OnChestReward?.Invoke(text, color);

        public static void ChestAnnouncement(string text, Color color) =>
            OnChestAnnouncement?.Invoke(text, color);

        public static void WaveAnnouncement(string text, float duration) =>
            OnWaveAnnouncement?.Invoke(text, duration);

        public static void MapRegenerated() => OnMapRegenerated?.Invoke();

        public static void ItemCollected(GameItem item) => OnItemCollected?.Invoke(item);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ClearSubscribers()
        {
            OnEnemyKilled = null;
            OnShotFired = null;
            OnShotResolved = null;
            OnPlayerDied = null;
            OnChestSpawned = null;
            OnChestRemoved = null;
            OnChestReward = null;
            OnChestAnnouncement = null;
            OnWaveAnnouncement = null;
            OnMapRegenerated = null;
            OnItemCollected = null;
        }
    }
}
