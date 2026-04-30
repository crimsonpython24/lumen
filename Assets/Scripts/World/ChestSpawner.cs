using System.Collections;
using System.Collections.Generic;
using Prototype4.Items;
using Prototype4.Player;
using UnityEngine;

namespace Prototype4.World
{
    public class ChestSpawner : MonoBehaviour
    {
        // manual singleton (not Singleton<T>) because ChestSpawner may share
        // a gameobject with WaveSpawner, so destroying the gameObject will kill both
        public static ChestSpawner Instance { get; private set; }

        [Header("Spawn Settings")]
        [SerializeField]
        [Tooltip("How many chests to spawn when a wave threshold is reached")]
        private int chestsPerSpawn = 3;

        private PlayerController player;
        private List<ChestPickup> activeChests = new List<ChestPickup>();

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        void Start()
        {
            if (player == null)
                player = FindFirstObjectByType<PlayerController>();
        }

        public void SpawnChest()
        {
            if (player == null)
                player = FindFirstObjectByType<PlayerController>();
            if (player == null || MapGenerator.Instance == null)
                return;

            int spawnedCount = 0;

            // Loop to spawn multiple chests
            for (int i = 0; i < chestsPerSpawn; i++)
            {
                Vector2 spawnPos = PickSpawnPosition();
                CreateChest(spawnPos);
                spawnedCount++;
            }

            // Fire the UI announcement once for the whole batch
            if (spawnedCount > 0)
            {
                string announcement =
                    spawnedCount > 1 ? $"{spawnedCount} NEW CHESTS SPAWNED" : "NEW CHEST SPAWNED";
                GameEvents.ChestAnnouncement(announcement, new Color(0.7f, 0.5f, 0.15f));
            }
        }

        Vector2 PickSpawnPosition()
        {
            MapGenerator map = MapGenerator.Instance;
            Vector2 playerPos = player.transform.position;

            Bounds bounds = map.mapBounds;
            float cellSize = ChestConstants.GRID_CELL_SIZE;

            int cols = Mathf.CeilToInt(bounds.size.x / cellSize);
            int rows = Mathf.CeilToInt(bounds.size.y / cellSize);

            float originX = bounds.min.x;
            float originY = bounds.min.y;

            var validCells = new List<(Vector2 center, float dist)>();

            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    Vector2 cellCenter = new Vector2(
                        originX + (c + 0.5f) * cellSize,
                        originY + (r + 0.5f) * cellSize
                    );

                    if (!MapGenerator.IsPositionValid(cellCenter, 0.5f))
                        continue;

                    float dist = Vector2.Distance(cellCenter, playerPos);
                    validCells.Add((cellCenter, dist));
                }
            }

            if (validCells.Count == 0)
                return MapGenerator.GetRandomValidPosition();

            validCells.Sort((a, b) => a.dist.CompareTo(b.dist));

            float power = ChestConstants.SPAWN_DISTANCE_POWER;
            float totalWeight = 0f;
            float[] weights = new float[validCells.Count];
            float rankDivisor = Mathf.Max(validCells.Count - 1, 1);

            for (int i = 0; i < validCells.Count; i++)
            {
                float normalizedRank = i / rankDivisor;
                weights[i] = Mathf.Pow(normalizedRank, power);
                totalWeight += weights[i];
            }

            float roll = Random.value * totalWeight;
            float cumulative = 0f;
            int selectedIndex = validCells.Count - 1;

            for (int i = 0; i < validCells.Count; i++)
            {
                cumulative += weights[i];
                if (roll <= cumulative)
                {
                    selectedIndex = i;
                    break;
                }
            }

            Vector2 center = validCells[selectedIndex].center;
            float halfCell = cellSize / 2f;

            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector2 pos =
                    center
                    + new Vector2(
                        Random.Range(-halfCell, halfCell),
                        Random.Range(-halfCell, halfCell)
                    );
                if (MapGenerator.IsPositionValid(pos, 0.5f))
                    return pos;
            }

            return center;
        }

        void CreateChest(Vector2 position)
        {
            GameObject chestObj = new GameObject("Chest");
            chestObj.transform.position = new Vector3(position.x, position.y, 0f);

            ChestPickup pickup = chestObj.AddComponent<ChestPickup>();
            pickup.spawnWave = WaveSpawner.Instance != null ? WaveSpawner.Instance.CurrentWave : 1;
            activeChests.Add(pickup);

            GameEvents.ChestSpawned(pickup);
            // REMOVED: GameEvents.ChestAnnouncement from here, moved to SpawnChest()
        }

        public void RemoveChest(ChestPickup chest)
        {
            if (activeChests.Remove(chest))
                GameEvents.ChestRemoved(chest);
        }

        public void ClearAllChests()
        {
            var snapshot = new List<ChestPickup>(activeChests);
            foreach (var chest in snapshot)
            {
                if (chest != null)
                {
                    GameEvents.ChestRemoved(chest);
                    Destroy(chest.gameObject);
                }
            }
            activeChests.Clear();
        }

        public void ExpireOldChests(int currentWave)
        {
            var snapshot = new List<ChestPickup>(activeChests);
            foreach (var chest in snapshot)
            {
                if (chest == null)
                    continue;

                if (chest.spawnWave < currentWave)
                {
                    GameEvents.ChestRemoved(chest);
                    activeChests.Remove(chest);
                    Destroy(chest.gameObject);
                }
                else
                {
                    chest.SetExpiring();
                }
            }
        }

        public IReadOnlyList<ChestPickup> ActiveChests => activeChests;

        public void RevalidateChestPositions()
        {
            if (MapGenerator.Instance == null)
                return;

            foreach (var chest in activeChests)
            {
                if (chest == null)
                    continue;

                Vector2 oldPos = chest.transform.position;
                if (MapGenerator.IsPositionValid(oldPos, 0.3f))
                    continue;

                Vector2 newPos = FindNearestValidPosition(oldPos);
                chest.transform.position = new Vector3(newPos.x, newPos.y, 0f);
            }
        }

        private Vector2 FindNearestValidPosition(Vector2 target)
        {
            MapGenerator map = MapGenerator.Instance;
            if (map == null)
                return target;

            Bounds bounds = map.mapBounds;
            float cellSize = ChestConstants.GRID_CELL_SIZE;

            int cols = Mathf.CeilToInt(bounds.size.x / cellSize);
            int rows = Mathf.CeilToInt(bounds.size.y / cellSize);
            float originX = bounds.min.x;
            float originY = bounds.min.y;

            float bestDistSq = float.MaxValue;
            Vector2 bestPos = Vector2.zero;
            bool found = false;

            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    Vector2 cellCenter = new Vector2(
                        originX + (c + 0.5f) * cellSize,
                        originY + (r + 0.5f) * cellSize
                    );

                    if (!MapGenerator.IsPositionValid(cellCenter, 0.3f))
                        continue;

                    float distSq = (cellCenter - target).sqrMagnitude;
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestPos = cellCenter;
                        found = true;
                    }
                }
            }

            return found ? bestPos : MapGenerator.GetRandomValidPosition();
        }

        public void ReregisterChests()
        {
            foreach (var chest in activeChests)
            {
                if (chest != null)
                    GameEvents.ChestSpawned(chest, true);
            }
        }

        public void ApplyTemporarySpeedBoost(float amount, float duration)
        {
            StartCoroutine(RunTemporarySpeedBoost(amount, duration));
        }

        public void ApplyTemporaryMagnetBoost(float amount, float duration)
        {
            StartCoroutine(RunTemporaryMagnetBoost(amount, duration));
        }

        IEnumerator RunTemporarySpeedBoost(float amount, float duration)
        {
            if (player != null)
                player.AddSpeed(amount);
            yield return new WaitForSeconds(duration);
            if (player != null)
                player.AddSpeed(-amount);
        }

        IEnumerator RunTemporaryMagnetBoost(float amount, float duration)
        {
            if (player != null)
                player.AddMagnetism(amount);
            yield return new WaitForSeconds(duration);
            if (player != null)
                player.AddMagnetism(-amount);
        }
    }
}
