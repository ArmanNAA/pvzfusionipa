using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    public class BoardSpawner
    {
        private const int mowerProtectionWaves = 2;
        private const float updateInterval = 1f;

        private readonly Dictionary<int, int> mowerStartWaves = new Dictionary<int, int>();
        public Board board;
        public List<SpawnData> spawnDatas = new List<SpawnData>();

        [Header("运行时数据")]
        public float timeTillNextWave;
        public int currentWave;
        public bool isWaitingForHugeWave;

        [Header("配置")]
        public float firstWaveTimer = 18f;
        public float waveInterval = 25f;
        public float hugeWaveTimer = 7.5f;
        public int maxWave;

        private float healthUpdater;
        private float currentHealth;
        private float currentSpawnHealth;

        public BoardSpawner(Board board)
        {
            this.board = board;
        }

        public void OnBoardStart()
        {
            timeTillNextWave = firstWaveTimer;
            currentWave = 0;
            isWaitingForHugeWave = false;
            board?.inGameUI?.HideWaveNotices();
        }

        internal void MowerStarted(int row)
        {
            mowerStartWaves[row] = currentWave;
        }

        internal bool HasMowerStarted(int row) => mowerStartWaves.ContainsKey(row);

        private List<int> GetUnprotectedRows(int wave)
        {
            List<int> rows = new List<int>();
            for (int r = 0; r < board.RowNum; r++)
            {
                if (!mowerStartWaves.TryGetValue(r, out int startWave) ||
                    wave < startWave || wave - startWave > mowerProtectionWaves)
                    rows.Add(r);
            }
            return rows;
        }

        public void OnUpdate(float dt)
        {
            if (board == null || currentWave >= maxWave)
                return;

            if (!isWaitingForHugeWave)
                SpawnHealthUpdater(dt);
            timeTillNextWave -= dt;

            if (timeTillNextWave <= 0f)
            {
                int nextWave = currentWave + 1;
                if (nextWave % 10 == 0 && !isWaitingForHugeWave)
                {
                    isWaitingForHugeWave = true;
                    timeTillNextWave = hugeWaveTimer;
                    board.inGameUI?.ShowHugeWave();
                    return;
                }

                isWaitingForHugeWave = false;
                currentWave = nextWave;
                SpawnWaveZombies(currentWave);

                if (currentWave == 1)
                    GameAPP.audioManager?.PlaySound(SoundType.FirstWave, 0.5f);
                if (currentWave % 10 == 0)
                    GameAPP.audioManager?.PlaySound(SoundType.Siren, 0.5f);
                if (currentWave == maxWave)
                    board.inGameUI?.ShowFinalWave();

                timeTillNextWave = currentWave < maxWave ? waveInterval : 0f;
            }
        }

        private void SpawnHealthUpdater(float dt)
        {
            healthUpdater += dt;
            if (healthUpdater < updateInterval) return;
            healthUpdater = 0f;

            currentHealth = 0f;
            for (int i = 0; i < board.zombies.Count; i++)
            {
                ZombieEntity z = board.zombies[i];
                if (z != null && z.IsThreat && z.TryGetEntityComponent(out HealthComponent hc))
                    currentHealth += hc.TotalHealth;
            }

            if (currentSpawnHealth > 0f && currentHealth < currentSpawnHealth * 0.3f && currentWave > 0 && currentWave < maxWave)
            {
                timeTillNextWave = Mathf.Min(timeTillNextWave, 2f);
            }
        }

        public List<ZombieEntity> SpawnWaveZombies(int wave)
        {
            List<ZombieEntity> spawned = new List<ZombieEntity>();
            if (board == null || spawnDatas == null || EntityManager.Instance == null)
                return spawned;

            currentSpawnHealth = 0f;
            int rowCount = board.RowNum;
            if (rowCount == 0)
                return spawned;

            List<int> availableRows = GetUnprotectedRows(wave);
            if (availableRows.Count == 0)
            {
                for (int row = 0; row < rowCount; row++)
                    availableRows.Add(row);
            }

            int[] rowCounts = new int[rowCount];
            foreach (SpawnData spawn in spawnDatas)
            {
                if (spawn?.zombies == null || spawn.wave != wave)
                    continue;

                foreach (ZombieSpawnData entry in spawn.zombies)
                {
                    if (entry != null && entry.row >= 0 && entry.row < rowCount)
                        rowCounts[entry.row]++;
                }
            }

            List<int> leastUsedRows = new List<int>(availableRows.Count);
            float baseSpawnX = GridManager.Instance != null ? GridManager.Instance.GetXFromColumn(Mathf.Max(0, board.ColumNum - 1)) + 1.5f : 7f;

            for (int i = 0; i < spawnDatas.Count; i++)
            {
                SpawnData sd = spawnDatas[i];
                if (sd == null || sd.wave != wave || sd.zombies == null)
                    continue;

                for (int j = 0; j < sd.zombies.Count; j++)
                {
                    ZombieSpawnData zsd = sd.zombies[j];
                    if (zsd == null || zsd.row >= rowCount)
                        continue;

                    int row = zsd.row;
                    if (row < 0)
                    {
                        row = PickSpawnRow(availableRows, rowCounts, leastUsedRows);
                        rowCounts[row]++;
                    }

                    float x = baseSpawnX + Random.Range(-0.5f, 0.5f);
                    ZombieEntity zombie = EntityManager.Instance.CreateZombie(board, zsd.zombieType, x, row);
                    if (zombie != null)
                    {
                        spawned.Add(zombie);
                        if (zombie.TryGetEntityComponent(out HealthComponent hc))
                            currentSpawnHealth += hc.TotalHealth;
                    }
                }
            }
            return spawned;
        }

        private static int PickSpawnRow(List<int> availableRows, int[] rowCounts, List<int> leastUsedRows)
        {
            int minCount = int.MaxValue;
            leastUsedRows.Clear();
            foreach (int row in availableRows)
            {
                int count = rowCounts[row];
                if (count < minCount)
                {
                    minCount = count;
                    leastUsedRows.Clear();
                }
                if (count == minCount)
                    leastUsedRows.Add(row);
            }
            return leastUsedRows[Random.Range(0, leastUsedRows.Count)];
        }
    }
}
