using System;
using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ.GameLevel
{
    public sealed class LevelDefinition
    {
        public sealed class Spawn
        {
            [JsonProperty(Required = Required.Always)]
            public string type;
            [JsonProperty(Required = Required.Always)]
            public int row;
            [JsonProperty(Required = Required.Always)]
            public int count;
        }

        public sealed class Wave
        {
            [JsonProperty(Required = Required.Always)]
            public int wave;
            [JsonProperty(Required = Required.Always)]
            public Spawn[] zombies;
        }

        public const int formatVersion = 1;
        public const int maxColumns = 10;
        public const int maxRows = 5;
        public const int maxWaves = 100;
        public const int maxZombiesPerWave = 51;
        public const int maxStartSun = 99999;
        public const string resourceFolder = "second/data/levels";

        [JsonProperty(Required = Required.Always)]
        public int version;
        [JsonProperty(Required = Required.Always)]
        public string levelId;
        [JsonProperty(Required = Required.Always)]
        public string name;
        [JsonProperty(Required = Required.Always)]
        public int columns;
        [JsonProperty(Required = Required.Always)]
        public int rows;
        [JsonProperty(Required = Required.Always)]
        public int startSun;
        [JsonProperty(Required = Required.Always)]
        public bool isNight;
        [JsonProperty(Required = Required.Always)]
        public float skySunInterval;
        [JsonProperty(Required = Required.Always)]
        public int maxWave;
        [JsonProperty(Required = Required.Always)]
        public float zombieCountMultiplier;
        [JsonProperty(Required = Required.Always)]
        public float firstWaveDelay;
        [JsonProperty(Required = Required.Always)]
        public float waveInterval;
        [JsonProperty(Required = Required.Always)]
        public float hugeWaveDelay;
        [JsonProperty(Required = Required.Always)]
        public string[] zombiePool;
        [JsonProperty(Required = Required.Always)]
        public string[][] terrain;
        [JsonProperty(Required = Required.Always)]
        public Wave[] waveOverrides;

        public static LevelDefinition Parse(string json)
        {
            try
            {
                JsonSerializerSettings settings = new JsonSerializerSettings
                {
                    MissingMemberHandling = MissingMemberHandling.Error,
                    MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
                    MaxDepth = 64
                };
                LevelDefinition def = JsonConvert.DeserializeObject<LevelDefinition>(json, settings);
                if (def == null)
                    throw new FormatException("关卡数据为空。");
                def.Validate();
                return def;
            }
            catch (FormatException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new FormatException("解析关卡数据失败：" + ex.Message, ex);
            }
        }

        public static LevelDefinition FromLevel(LevelData level)
        {
            if (level is ConfiguredLevelData configured)
                return configured.Definition;
            if (level == null)
                return null;

            string[][] grid = new string[level.RowNum][];
            for (int r = 0; r < level.RowNum; r++)
            {
                grid[r] = new string[level.ColumNum];
                for (int c = 0; c < level.ColumNum; c++)
                    grid[r][c] = level.GetGridType(c, r).ToString();
            }

            List<Wave> overrides = new List<Wave>();
            for (int w = 1; w <= level.MaxWave; w++)
            {
                if (!level.TryGetWaveOverride(w, out List<ZombieSpawnData> waveSpawns) || waveSpawns == null)
                    continue;
                List<Spawn> spawns = new List<Spawn>(waveSpawns.Count);
                for (int i = 0; i < waveSpawns.Count; i++)
                {
                    if (waveSpawns[i] == null) continue;
                    spawns.Add(new Spawn
                    {
                        type = waveSpawns[i].zombieType.ToString(),
                        row = waveSpawns[i].row,
                        count = 1
                    });
                }
                overrides.Add(new Wave { wave = w, zombies = spawns.ToArray() });
            }

            return new LevelDefinition
            {
                version = formatVersion,
                levelId = level.Level.ToString(),
                name = level.Name,
                columns = level.ColumNum,
                rows = level.RowNum,
                startSun = level.StartSun,
                isNight = level.IsNight,
                skySunInterval = level.SkySunInterval,
                maxWave = level.MaxWave,
                zombieCountMultiplier = level.ZombieCountMultiplier,
                firstWaveDelay = level.FirstWaveDelay,
                waveInterval = level.WaveInterval,
                hugeWaveDelay = level.HugeWaveDelay,
                zombiePool = level.ZombiesToSpawn != null
                    ? level.ZombiesToSpawn.ConvertAll(t => t.ToString()).ToArray()
                    : Array.Empty<string>(),
                terrain = grid,
                waveOverrides = overrides.ToArray()
            };
        }

        private static bool IsEnumName<T>(string value) where T : struct, Enum
        {
            return !string.IsNullOrEmpty(value) &&
                   Enum.TryParse(value, false, out T parsed) &&
                   Enum.IsDefined(typeof(T), parsed) &&
                   string.Equals(parsed.ToString(), value, StringComparison.Ordinal);
        }

        private static bool IsTime(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new FormatException(message);
        }

        private void Validate()
        {
            Require(version == formatVersion, "关卡数据版本不匹配。");
            Require(IsEnumName<Level>(levelId), "未登记的关卡编号 " + levelId + "。");
            Require(!string.IsNullOrWhiteSpace(name) && name.IndexOfAny(new[] { '\r', '\n' }) < 0, "关卡名称应为一行非空文字。");
            Require(columns >= 1 && columns <= maxColumns && rows >= 1 && rows <= maxRows,
                string.Format("当前庭院支持 1–{0} 列、1–{1} 行。", maxColumns, maxRows));
            Require(startSun >= 0 && startSun <= maxStartSun, "初始阳光超出范围。");
            Require(maxWave >= 1 && maxWave <= maxWaves, string.Format("波数应为 1–{0}。", maxWaves));
            Require(!float.IsNaN(zombieCountMultiplier) && !float.IsInfinity(zombieCountMultiplier) && zombieCountMultiplier > 0f && zombieCountMultiplier <= 100f, "出怪倍率超出范围。");
            Require(IsTime(skySunInterval) && IsTime(firstWaveDelay) && IsTime(waveInterval) && IsTime(hugeWaveDelay), "时间参数无效。");

            HashSet<string> checkedZombies = new HashSet<string>(StringComparer.Ordinal);
            if (zombiePool != null)
            {
                for (int i = 0; i < zombiePool.Length; i++)
                    ValidateZombie(zombiePool[i], checkedZombies);
            }

            if (terrain != null)
            {
                Require(terrain.Length == rows, "地形行数不匹配。");
                for (int r = 0; r < terrain.Length; r++)
                {
                    Require(terrain[r] != null && terrain[r].Length == columns, "地形列数不匹配。");
                    for (int c = 0; c < terrain[r].Length; c++)
                        Require(IsEnumName<GridType>(terrain[r][c]), "无效地形类型 " + terrain[r][c] + "。");
                }
            }

            HashSet<int> seenWaves = new HashSet<int>();
            if (waveOverrides != null)
            {
                for (int i = 0; i < waveOverrides.Length; i++)
                {
                    Wave w = waveOverrides[i];
                    Require(w != null && w.wave >= 1 && w.wave <= maxWave, "覆盖波次超出范围。");
                    Require(seenWaves.Add(w.wave), "重复覆盖同一波次。");
                    int total = 0;
                    if (w.zombies != null)
                    {
                        for (int j = 0; j < w.zombies.Length; j++)
                        {
                            Spawn sp = w.zombies[j];
                            Require(sp != null && sp.count > 0, "波次僵尸数量无效。");
                            ValidateZombie(sp.type, checkedZombies);
                            Require(sp.row == -1 || (sp.row >= 0 && sp.row < rows), "波次僵尸行号无效。");
                            total += sp.count;
                        }
                    }
                    Require(total <= maxZombiesPerWave, "单波僵尸总数超出上限。");
                }
            }
        }

        private static void ValidateZombie(string type, HashSet<string> checkedTypes)
        {
            Require(IsEnumName<ZombieType>(type), "未登记的僵尸类型 " + type + "。");
            if (!checkedTypes.Add(type))
                return;

            ZombieDataAsset data = Resources.Load<ZombieDataAsset>("second/data/entitydata/zombiedata/" + type);
            GameObject prefab = Resources.Load<GameObject>("gameentity/zombie/prefabs/" + type);

            if (data == null || prefab == null || !prefab.TryGetComponent<ZombieEntity>(out _))
                throw new FormatException("僵尸 " + type + " 缺少数值或预制体。");
        }
    }
}
