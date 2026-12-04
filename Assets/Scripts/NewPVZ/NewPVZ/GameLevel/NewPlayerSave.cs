using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace NewPVZ.GameLevel
{
    internal sealed class NewPlayerSave
    {
        public sealed class Data
        {
            [JsonProperty(Required = Required.Always)]
            public DaytimeData daytime;
            public GameConfig gameConfig;
        }

        public sealed class DaytimeData
        {
            [JsonProperty(Required = Required.Always)]
            public List<Level> completedLevels;
            [JsonProperty(Required = Required.Always)]
            public List<Level> rewardedLevels;
            [JsonProperty(Required = Required.Always)]
            public PlantType[] unlockedPlants;
            [JsonProperty(Required = Required.Always)]
            public PlantType[] unlockedRecipes;
            public PendingData pendingReward;
        }

        public sealed class PendingData
        {
            [JsonProperty(Required = Required.Always)]
            public Level level;
            [JsonProperty(Required = Required.Always)]
            public int pickCount;
            [JsonProperty(Required = Required.Always)]
            public PlantType[] options;
            public PlantType? newPlant;
        }

        private const string fileName = "newSaveData.json";
        private static readonly JsonSerializerSettings settings;

        internal string FilePath { get; }
        internal bool Exists => File.Exists(FilePath);

        static NewPlayerSave()
        {
            settings = new JsonSerializerSettings
            {
                Formatting = Formatting.Indented,
                MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
                TypeNameHandling = TypeNameHandling.None
            };
            settings.Converters.Add(new StringEnumConverter());
        }

        internal NewPlayerSave(string directory)
        {
            string baseDir = string.IsNullOrWhiteSpace(directory) ? GetPlayerSaveDirectory() : directory;
            FilePath = Path.Combine(Path.GetFullPath(baseDir), fileName);
        }

        internal static string GetPlayerSaveDirectory()
        {
            string playerName = null;
            try
            {
                Type gameAppType = Type.GetType("GameAPP, Assembly-CSharp");
                if (gameAppType != null)
                {
                    FieldInfo field = gameAppType.GetField("playerName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    if (field != null)
                        playerName = field.GetValue(null) as string;
                }
                if (string.IsNullOrWhiteSpace(playerName))
                {
                    Type profilesType = Type.GetType("EvolutionSaveProfiles, Assembly-CSharp");
                    PropertyInfo currentProp = profilesType?.GetProperty("Current", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    object current = currentProp?.GetValue(null);
                    string selectedId = profilesType?.GetProperty("SelectedId", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(current) as string;
                    if (!string.IsNullOrWhiteSpace(selectedId) && !string.Equals(selectedId, "default", StringComparison.OrdinalIgnoreCase))
                        playerName = selectedId;
                }
            }
            catch
            {
                playerName = null;
            }
            return PlayerSaveDirectory.GetDirectory(playerName);
        }

        internal Data Read()
        {
            try
            {
                string json = File.ReadAllText(FilePath);
                JObject doc = JObject.Parse(json);
                UpgradeDaytimeProgress(doc);

                if (doc["gameConfig"] is JObject configObj)
                {
                    JToken speedTok = configObj["gameSpeed"];
                    if (speedTok == null || speedTok.Type != JTokenType.Integer ||
                        !int.TryParse(speedTok.ToString(), out int spd) || spd < 1 || spd > 3)
                    {
                        configObj.Remove("gameSpeed");
                    }
                }
                else
                {
                    doc.Remove("gameConfig");
                }

                JsonSerializer serializer = JsonSerializer.Create(settings);
                JObject daytime = doc["daytime"] as JObject;
                JToken pending = daytime?["pendingReward"];
                daytime?.Remove("pendingReward");
                Data data = doc.ToObject<Data>(serializer);
                if (pending != null && pending.Type != JTokenType.Null)
                {
                    try
                    {
                        data.daytime.pendingReward = pending.ToObject<PendingData>(serializer);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"读取待领奖励失败，将根据通关记录重新准备：{ex.Message}");
                    }
                }
                return data;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"读取 NewPVZ 存档失败 {FilePath}：{ex.Message}");
                return null;
            }
        }

        private static void UpgradeDaytimeProgress(JObject document)
        {
            if (document == null) return;
            if (!(document["daytime"] is JObject daytime)) return;
            if (daytime["completedLevels"] != null || daytime["rewardedLevels"] != null) return;

            JToken clearedToken = daytime["clearedCount"];
            if (clearedToken == null || clearedToken.Type != JTokenType.Integer) return;

            if (!int.TryParse(clearedToken.ToString(), out int clearedCount)) return;
            daytime.Remove("clearedCount");

            Level[] mainLevels = ((Level[])Enum.GetValues(typeof(Level)))
                .Where(l => (int)l >= 0 && (int)l < 1000)
                .ToArray();
            clearedCount = Mathf.Clamp(clearedCount, 0, mainLevels.Length);
            List<Level> rewarded = mainLevels.Take(clearedCount).ToList();
            List<Level> completed = new List<Level>(rewarded);

            if (clearedCount < mainLevels.Length && daytime["pendingReward"] is JObject pending)
            {
                Level nextLevel = mainLevels[clearedCount];
                JToken pendingLevel = pending["level"];
                if (pendingLevel == null || pendingLevel.Type == JTokenType.Null)
                {
                    pending["level"] = nextLevel.ToString();
                    completed.Add(nextLevel);
                }
                else if (Enum.TryParse(pendingLevel.ToString(), out Level level) && level == nextLevel)
                {
                    completed.Add(nextLevel);
                }
            }

            daytime["completedLevels"] = JArray.FromObject(completed);
            daytime["rewardedLevels"] = JArray.FromObject(rewarded);
        }

        internal bool TryWrite(Data data) => TryWriteFile(FilePath, data);

        internal static bool TryWriteFile<T>(string filePath, T data)
        {
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonConvert.SerializeObject(data, settings);
                string tmp = filePath + ".tmp";
                File.WriteAllText(tmp, json);
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    try
                    {
                        ReplaceFile(filePath, tmp);
                        return true;
                    }
                    catch (IOException) when (attempt < 2 && File.Exists(tmp))
                    {
                        System.Threading.Thread.Sleep((attempt + 1) * 50);
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"写入 NewPVZ 存档失败 {filePath}：{ex.Message}");
                return false;
            }
        }

        private static void ReplaceFile(string filePath, string temporary)
        {
            if (File.Exists(filePath))
                File.Replace(temporary, filePath, null);
            else
                File.Move(temporary, filePath);
        }
    }
}
