using System.Collections;
using System.Collections.Generic;
using Prototype4.Combat;
using Prototype4.Core;
using Prototype4.Items;
using Prototype4.Player;
using Prototype4.UI;
using UnityEngine;

namespace Prototype4.World
{
    public class WaveSpawner : Singleton<WaveSpawner>
    {
        [Header("References")]
        [SerializeField]
        private PlayerController player;

        // REMOVED: private GameObject enemyPrefab; (Replaced by Wave-specific lists below)

        [SerializeField]
        private InterWavePanelManager interWavePanel;

        [Header("Wave Settings")]
        [SerializeField]
        private int currentWave = 0;

        [SerializeField]
        private float timeBetweenWaves = 3f;

        [SerializeField]
        private float announcementDuration = 0.55f;

        [Header("Spawn Settings")]
        [SerializeField]
        private float spawnBuffer = 1.5f;

        [SerializeField]
        private float minimumSpawnDistance = 3f;

        [SerializeField]
        private float spawnRateMultiplier = 1.75f;

        [Header("Last Stand Spawning")]
        [SerializeField]
        private float lastStandSpawnDistance = 3.5f;

        [SerializeField]
        private float lastStandSpawnInterval = 0.5f;

        [Header("Mid-Wave Upgrade Settings")]
        [SerializeField]
        // 5x^1.75
        private int[] killThresholds = { 5, 17, 34, 57, 84, 115 };

        [SerializeField]
        private int currentThresholdIndex = 0;

        [HideInInspector]
        [SerializeField]
        private int killsAtLastUpgrade = 0;

        public int CurrentWave => currentWave;
        public bool IsWaveActive => isWaveActive;
        public float WaveEndTime => waveEndTime;
        public float CurrentWaveDuration => currentWaveDuration;
        public int CurrentThresholdIndex => currentThresholdIndex;
        public int[] KillThresholds => killThresholds;
        public int KillsAtLastUpgrade => killsAtLastUpgrade;

        // --- NEW: Weighted Spawn Classes ---
        [System.Serializable]
        public class EnemySpawnWeight
        {
            public GameObject enemyPrefab;

            [Tooltip("Higher number = higher chance to spawn")]
            [Range(1, 100)]
            public int weight = 10;
        }

        [System.Serializable]
        public class Wave
        {
            public string name;
            public float duration = 40f;
            public float spawnRate;

            [Header("Enemy Types & Weights")]
            public List<EnemySpawnWeight> allowedEnemies; // NEW: Replaces the single prefab
        }

        // -----------------------------------

        public Wave[] waves;

        private float nextSpawnTime = 0f;
        private float waveEndTime = 0f;
        private float currentWaveDuration = 0f;

        private bool isWaveActive = false;

        private InWaveStatsHUD statsHUD;
        private ChestSpawner chestSpawner;

        public List<Enemy> Enemies { private set; get; } = new();

        void Start()
        {
            if (FindFirstObjectByType<MapGenerator>() == null)
            {
                new GameObject("MapGenerator").AddComponent<MapGenerator>();
            }

            if (player == null)
                player = FindFirstObjectByType<PlayerController>();
            if (interWavePanel == null)
                interWavePanel = FindFirstObjectByType<InterWavePanelManager>();

            if (waves == null || waves.Length == 0)
            {
                Debug.LogError("ERROR: No waves configured!");
                return;
            }

            statsHUD = FindFirstObjectByType<InWaveStatsHUD>();

            chestSpawner = FindFirstObjectByType<ChestSpawner>();
            if (chestSpawner == null)
                chestSpawner = gameObject.AddComponent<ChestSpawner>();

            StartCoroutine(WaitAndStartNextWave());
        }

        void Update()
        {
            if (player == null)
                return;

            if (
                isWaveActive
                && GameStatsManager.Instance != null
                && currentThresholdIndex < killThresholds.Length
            )
            {
                int totalKills = GameStatsManager.Instance.EnemiesKilled;
                int killsSinceLastChest = totalKills - killsAtLastUpgrade;

                if (killsSinceLastChest >= killThresholds[currentThresholdIndex])
                {
                    killsAtLastUpgrade = totalKills;
                    currentThresholdIndex++;

                    if (chestSpawner != null)
                        chestSpawner.SpawnChest();
                }
            }

            if (!isWaveActive)
                return;

            if (player.IsLastStand)
            {
                HandleLastStandSpawning();
                return;
            }

            HandleWaveSpawning();
        }

        void HandleWaveSpawning()
        {
            if (Time.time >= waveEndTime)
            {
                EndCurrentWave();
                return;
            }

            if (Time.time >= nextSpawnTime)
            {
                SpawnEnemy();
                nextSpawnTime = Time.time + waves[currentWave - 1].spawnRate * spawnRateMultiplier;
            }
        }

        void EndCurrentWave()
        {
            isWaveActive = false;

            FreezeAllEnemies();
            DestroyAllActiveBullets();

            if (GameStatsManager.Instance != null)
            {
                GameStatsManager.Instance.CompleteWave(currentWave);
            }

            if (currentWave < waves.Length)
            {
                StartCoroutine(WaitAndStartNextWave());
            }
            else
            {
                Debug.Log("ALL WAVES COMPLETE! PLAYER WINS!");
                if (GameStatsManager.Instance != null)
                {
                    GameStatsManager.Instance.ShowWinScreen();
                }
            }
        }

        private bool waitingForPanel = false;

        IEnumerator WaitAndStartNextWave()
        {
            if (interWavePanel == null)
                interWavePanel = FindFirstObjectByType<InterWavePanelManager>();

            if (interWavePanel != null)
            {
                if (currentWave > 0)
                    yield return new WaitForSeconds(0.5f);
                else
                    yield return new WaitForSeconds(0.1f);

                waitingForPanel = true;

                interWavePanel.ShowPanel(
                    currentWave == 0
                        ? InterWavePanelManager.ShopType.Initial
                        : InterWavePanelManager.ShopType.WaveEnd
                );

                while (waitingForPanel)
                {
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(timeBetweenWaves);
            }

            StartCoroutine(StartNextWave());
        }

        public void OnInterWavePanelClosed()
        {
            waitingForPanel = false;
        }

        void FreezeAllEnemies()
        {
            foreach (Enemy e in Enemies)
            {
                if (e != null && !e.IsDead)
                    e.Freeze();
            }
        }

        void KillAllActiveEnemies()
        {
            List<Enemy> snapshot = new List<Enemy>(Enemies);
            foreach (Enemy e in snapshot)
            {
                if (e != null)
                    e.KillAtWaveEnd();
            }
        }

        void DestroyAllActiveBullets()
        {
            if (player != null && player.Gun != null)
                player.Gun.ReleaseAllBullets();
        }

        void DestroyAllActiveBatteries()
        {
            LightBattery[] batteries = FindObjectsByType<LightBattery>(FindObjectsSortMode.None);
            foreach (LightBattery bat in batteries)
            {
                if (bat != null)
                    Destroy(bat.gameObject);
            }
        }

        void HandleLastStandSpawning()
        {
            if (Time.time >= nextSpawnTime)
            {
                SpawnEnemyAtFixedDistance(lastStandSpawnDistance);
                nextSpawnTime = Time.time + lastStandSpawnInterval;
            }
        }

        IEnumerator StartNextWave()
        {
            KillAllActiveEnemies();
            DestroyAllActiveBatteries();

            if (chestSpawner != null && currentWave > 0)
                chestSpawner.ExpireOldChests(currentWave);

            currentWave++;

            if (currentWave > 1 && MapGenerator.Instance != null)
            {
                MapGenerator.Instance.RegenerateMap();
                if (statsHUD != null)
                    statsHUD.RebuildMinimap();
                if (chestSpawner != null)
                    chestSpawner.RevalidateChestPositions();
            }

            if (player != null)
            {
                if (MapGenerator.Instance != null)
                {
                    Vector2 center = MapGenerator.Instance.roomRects[0].center;
                    player.transform.position = new Vector3(
                        center.x,
                        center.y,
                        player.transform.position.z
                    );
                }

                player.SetInputDisabled(true);
                player.RefillLightToMax();
                player.ResetLastStandChance();
            }

            yield return null;

            string announcementText = "WAVE " + currentWave;
            yield return StartCoroutine(ShowWaveAnnouncement(announcementText));

            if (player != null)
                player.SetInputDisabled(false);

            if (GameStatsManager.Instance != null)
                GameStatsManager.Instance.StartTimer();

            float waveDuration = waves[currentWave - 1].duration;
            currentWaveDuration = waveDuration;
            waveEndTime = Time.time + waveDuration;

            isWaveActive = true;
        }

        IEnumerator ShowWaveAnnouncement(string message)
        {
            if (statsHUD != null)
            {
                statsHUD.ShowAnnouncement(message, announcementDuration);
                yield return new WaitForSeconds(announcementDuration + 0.2f);
            }
        }

        // --- NEW: Helper method to pick a random enemy based on weight ---
        GameObject GetRandomEnemyPrefabForCurrentWave()
        {
            // Failsafe if currentWave is out of bounds
            if (currentWave < 1 || currentWave > waves.Length)
                return null;

            Wave currentWaveData = waves[currentWave - 1];

            if (currentWaveData.allowedEnemies == null || currentWaveData.allowedEnemies.Count == 0)
            {
                Debug.LogWarning($"No enemies configured for Wave {currentWave}!");
                return null;
            }

            // Calculate total weight
            int totalWeight = 0;
            foreach (var enemySettings in currentWaveData.allowedEnemies)
            {
                totalWeight += enemySettings.weight;
            }

            // Roll a random number between 0 and totalWeight
            int randomRoll = Random.Range(0, totalWeight);
            int currentWeightSum = 0;

            // Figure out which enemy the random roll hit
            foreach (var enemySettings in currentWaveData.allowedEnemies)
            {
                currentWeightSum += enemySettings.weight;
                if (randomRoll < currentWeightSum)
                {
                    return enemySettings.enemyPrefab;
                }
            }

            // Fallback (should theoretically never reach here)
            return currentWaveData.allowedEnemies[0].enemyPrefab;
        }

        // -----------------------------------------------------------------

        void SpawnEnemy()
        {
            float currentLight = player.LightRadius;
            float spawnDist = currentLight + spawnBuffer;
            if (spawnDist < minimumSpawnDistance)
                spawnDist = minimumSpawnDistance;
            SpawnEnemyAtFixedDistance(spawnDist);
        }

        void SpawnEnemyAtFixedDistance(float distance)
        {
            // NEW: Get the dynamically chosen prefab
            GameObject prefabToSpawn = GetRandomEnemyPrefabForCurrentWave();
            if (prefabToSpawn == null)
                return;

            Vector2 spawnPos = Vector2.zero;
            bool valid = false;

            for (int i = 0; i < 15; i++)
            {
                Vector2 randomDir = Random.insideUnitCircle.normalized;
                spawnPos = (Vector2)player.transform.position + (randomDir * distance);

                if (MapGenerator.Instance == null || MapGenerator.IsPositionValid(spawnPos, 0.3f))
                {
                    valid = true;
                    break;
                }
            }

            if (!valid && MapGenerator.Instance != null)
            {
                spawnPos = MapGenerator.GetRandomValidPosition();
            }

            // NEW: Instantiate the dynamically chosen prefab instead of the hardcoded one
            GameObject enemyObj = Instantiate(prefabToSpawn, spawnPos, Quaternion.identity);

            Enemy enemy = enemyObj.GetComponent<Enemy>();
            if (enemy)
                Enemies.Add(enemy);
        }

        public void RemoveEnemy(Enemy enemy)
        {
            Enemies.Remove(enemy);
        }
    }
}
