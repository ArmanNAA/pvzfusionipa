using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using GameLevel.IZ;
using UnityEngine;

namespace GameLevel
{
    public enum LevelSource { Explore, IZ, Custom, LegacyText }

    public sealed class LevelEntry
    {
        public LevelSource Source { get; internal set; }
        public string Name { get; internal set; }
        public int LevelNumber => Data?.LevelNumber ?? 0;
        public SceneType SceneType => Data?.SceneType ?? default;
        public bool CanPreview => Data != null;
        public LevelData Data { get; internal set; }
        public string AssetName { get; internal set; }
        public string LegacyText { get; internal set; }
    }

    public class LevelLoader
    {
        private const int MaxCustomJsonBytes = 4 * 1024 * 1024;
        private static readonly Regex NumberPrefix = new Regex(@"^\d+");
        private static readonly Regex LegacySceneName = new Regex(
            @"^(?<key>\s*""SceneType""[ \t]*:[ \t]*)(?<scene>[A-Za-z_]\w*)", RegexOptions.Multiline);
        private readonly LevelRegistry registry;
        private readonly string customFolder;
        private readonly List<string> issues = new List<string>();
        public IReadOnlyList<string> Issues => issues;

        public LevelLoader(LevelRegistry registry) : this(registry, LevelConstants.LevelFolderPath) { }

        public LevelLoader(LevelRegistry registry, string customFolder)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
            this.customFolder = customFolder ?? throw new ArgumentNullException(nameof(customFolder));
        }

        public void LoadAllLevels()
        {
            issues.Clear();
            registry.Clear();
            LoadPackaged("leveldata/explore", LevelSource.Explore);
            LoadPackaged("izleveldata", LevelSource.IZ);
            LoadPackaged("leveldata/levels", LevelSource.LegacyText);
            LoadPackaged("leveldata/challenge", LevelSource.LegacyText);
            LoadDynamicLevels();
            LoadPredefinedLevels();
            // Travel 1 keeps its catalog identity while the wave builder selects its hard-land roster.
            registry.RegisterPredefinedLevel(new LegacyPackagedLevel(LevelType.Challenge,
                (int)ChallengeLevel.Travel1, "旅行 1", (int)global::SceneType.Day, 10, Array.Empty<int>()));
        }

        private void LoadPredefinedLevels()
        {
            var baseType = typeof(LevelData);
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (System.Reflection.ReflectionTypeLoadException ex) { types = ex.Types; }
                catch { continue; }
                if (types == null) continue;
                foreach (var t in types)
                {
                    if (t == null || t.IsAbstract || !baseType.IsAssignableFrom(t)) continue;
                    if (t == typeof(CustomLevelData)) continue;
                    if (t.GetConstructor(Type.EmptyTypes) == null) continue;
                    try
                    {
                        if (Activator.CreateInstance(t) is LevelData data && data.LevelNumber > 0)
                            registry.RegisterPredefinedLevel(data);
                    }
                    catch
                    {
                    }
                }
            }
        }

        private void LoadPackaged(string path, LevelSource source)
        {
            foreach (var asset in Resources.LoadAll<TextAsset>(path).OrderBy(asset => asset.name, StringComparer.Ordinal))
            {
                if (TryRead(asset.text, asset.name, source, out var entry, out string error))
                    registry.RegisterEntry(entry);
                else
                    issues.Add(path + "/" + asset.name + ": " + error);
            }
        }

        public void LoadDynamicLevels()
        {
            string[] files;
            try
            {
                files = Directory.GetFiles(customFolder, LevelConstants.JsonExtension);
            }
            catch (DirectoryNotFoundException)
            {
                files = Array.Empty<string>();
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                issues.Add(customFolder + ": " + error.Message);
                return;
            }

            registry.ClearDynamic();
            foreach (string path in files.OrderBy(file => file, StringComparer.Ordinal))
            {
                try
                {
                    if (new FileInfo(path).Length > MaxCustomJsonBytes)
                    {
                        issues.Add(Path.GetFileName(path) + ": Custom JSON exceeds 4 MiB.");
                        continue;
                    }
                    if (TryRead(File.ReadAllText(path), Path.GetFileNameWithoutExtension(path), LevelSource.Custom, out var entry, out string error))
                        registry.RegisterEntry(entry);
                    else
                        issues.Add(Path.GetFileName(path) + ": " + error);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    issues.Add(Path.GetFileName(path) + ": " + ex.Message);
                }
            }
        }

        public static bool TryRead(string text, string assetName, LevelSource source, out LevelEntry entry, out string error)
        {
            entry = null;
            error = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                error = "The level has no content.";
                return false;
            }
            var candidate = new LevelEntry { Source = source, Name = assetName, AssetName = assetName };
            try
            {
                switch (source)
                {
                    case LevelSource.Explore:
                    {
                        var data = JsonUtility.FromJson<global::LevelData>(text);
                        if (!TryBuildExploreLevel(data, assetName, out var level))
                            throw new ArgumentException("Invalid Explore scene, ID, wave count or required roster.");
                        candidate.Data = level;
                        break;
                    }
                    case LevelSource.IZ:
                    {
                        var data = JsonUtility.FromJson<IZDocument>(text);
                        string prefix = NumberPrefix.Match(assetName ?? string.Empty).Value;
                        if (data == null || !int.TryParse(prefix, NumberStyles.None, CultureInfo.InvariantCulture, out int id)
                            || id <= 0 || !IsScene(data.sceneType) || data.plants == null || data.zombietTypes == null)
                            throw new ArgumentException("Invalid IZ scene, filename ID or required roster.");
                        candidate.Data = new PackagedIZLevel(data, id, assetName);
                        break;
                    }
                    case LevelSource.Custom:
                    {
                        var data = JsonUtility.FromJson<SerializedLevelData>(text);
                        if (data == null || data.levelNumber <= 0 || !IsScene((int)data.sceneType) || string.IsNullOrWhiteSpace(data.name))
                            throw new ArgumentException("Custom levels need a positive ID, an available scene and a name.");
                        if ((data.plantStatOverrides == null || data.plantStatOverrides.Count == 0)
                            && text.Contains("\"plantDatas\""))
                        {
                            var nativeStats = JsonUtility.FromJson<NativePlantStatsDocument>(text)?.plantDatas;
                            data.plantStatOverrides = nativeStats?.Where(stat => stat != null && stat.maxHealth > 0).ToList();
                        }
                        candidate.Data = data.BuildLevel();
                        candidate.Name = data.name;
                        break;
                    }
                    case LevelSource.LegacyText:
                        candidate.LegacyText = text;
                        candidate.Data = ParseLegacy(text, assetName);
                        break;
                    default:
                        throw new ArgumentException("Unknown level source.");
                }
                entry = candidate;
                return true;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                error = ex.Message;
                return false;
            }
        }

        private static bool IsScene(int scene) => Enum.IsDefined(typeof(SceneType), scene);

        internal static bool TryBuildExploreLevel(global::LevelData data, string name, out LevelData level)
        {
            level = null;
            if (data == null || (int)data.level <= 0 || !IsScene((int)data.sceneType) || data.maxWave <= 0
                || data.zombiesToAppear == null || data.prePlant == null) return false;
            level = new ExploreLevel(data, name);
            return true;
        }

        internal static void PlaceInitialPlants(Board board, IReadOnlyList<SavePlantData> plants)
        {
            var creator = board.createPlant;
            if (creator == null || board.boxType == null) return;
            int rows = Math.Min(board.roadNum, board.boxType.GetLength(1));
            int columns = board.boxType.GetLength(0);
            foreach (var spec in plants)
            {
                if (spec == null || spec.thePlantColumn < 0 || spec.thePlantColumn >= columns
                    || spec.thePlantRow < 0 || spec.thePlantRow >= rows
                    || GameAPP.plantPrefab[(int)spec.thePlantType] == null) continue;
                var instance = creator.SetPlant(spec.thePlantColumn, spec.thePlantRow,
                    (int)spec.thePlantType, isFreeSet: true);
                if (spec.thePlantHealth > 0 && instance != null && instance.TryGetComponent<Plant>(out var plant))
                    plant.thePlantHealth = Math.Min(plant.thePlantMaxHealth, spec.thePlantHealth);
            }
        }

        private static string RemoveTrailingCommas(string text)
        {
            var normalized = new StringBuilder(text.Length);
            bool inString = false;
            bool escaped = false;
            for (int i = 0; i < text.Length; i++)
            {
                char current = text[i];
                if (inString)
                {
                    if (escaped) escaped = false;
                    else if (current == '\\') escaped = true;
                    else if (current == '"') inString = false;
                }
                else if (current == '"') inString = true;
                else if (current == ',')
                {
                    int next = i + 1;
                    while (next < text.Length && char.IsWhiteSpace(text[next])) next++;
                    if (next < text.Length && (text[next] == ']' || text[next] == '}')) continue;
                }
                normalized.Append(current);
            }
            return normalized.ToString();
        }

        private static LevelData ParseLegacy(string text, string assetName)
        {
            // Accept the packaged legacy text dialect without modifying the authored files.
            string json = RemoveTrailingCommas(text);
            json = LegacySceneName.Replace(json, match =>
                Enum.TryParse<global::SceneType>(match.Groups["scene"].Value, out var scene)
                    ? match.Groups["key"].Value + ((int)scene).ToString(CultureInfo.InvariantCulture)
                    : match.Value);
            var data = JsonUtility.FromJson<LegacyDocument>(json);
            if (data == null) throw new ArgumentException("Invalid legacy level text.");
            if (data.allowZombies != null && IsScene(data.SceneType) && data.Wave > 0)
            {
                bool drawCards = string.Equals(assetName, "DrawCards", StringComparison.OrdinalIgnoreCase);
                return new LegacyPackagedLevel(LevelType.Challenge,
                    drawCards ? (int)ChallengeLevel.DrawCards : (int)ChallengeLevel.Travel1,
                    assetName, data.SceneType, drawCards ? 100 : data.Wave, data.allowZombies);
            }
            if (data.zombiesToAppear != null && Enum.IsDefined(typeof(LevelType), data.levelType)
                && data.levelNumber > 0 && IsScene(data.sceneType) && data.maxWave > 0)
                return new LegacyPackagedLevel((LevelType)data.levelType, data.levelNumber, assetName,
                    data.sceneType, data.maxWave, data.zombiesToAppear);
            throw new ArgumentException("The legacy level lacks a valid roster or scene.");
        }

#pragma warning disable 0649 // Model fields are populated by JsonUtility.
        [Serializable]
        private class LegacyDocument
        {
            public int levelType;
            public int levelNumber;
            public int sceneType;
            public int SceneType;
            public int maxWave;
            public int Wave;
            public int[] zombiesToAppear;
            public int[] allowZombies;
        }

        [Serializable]
        private class NativePlantStatsDocument
        {
            public List<CustomPlantStats> plantDatas;
        }

        [Serializable]
        private class IZDocument
        {
            public SavePlantData[] plants;
            public int theSun;
            public int[] zombietTypes;
            public int dropSunPerPlant;
            public int recommendDifficulty;
            public int redlineColumn;
            public int sceneType;
            public string tips;
        }

#pragma warning restore 0649

        private sealed class LegacyPackagedLevel : LevelData
        {
            public LegacyPackagedLevel(LevelType type, int number, string name, int scene, int wave, int[] roster)
            {
                LevelType = type;
                LevelNumber = number;
                Name = name;
                SceneType = (global::SceneType)scene;
                MaxWave = wave;
                SpawnZombies = roster.Select(zombie => (ZombieType)zombie).ToList();
            }
        }

        private sealed class ExploreLevel : LevelData
        {
            private readonly bool usesConveyor;

            public override int StartSun { get; }
            public override IReadOnlyList<SavePlantData> InitialPlants { get; }
            public override LevelType LevelType { get => global::LevelType.Explore; set { } }

            public ExploreLevel(global::LevelData data, string name)
            {
                Name = name;
                LevelNumber = (int)data.level;
                SceneType = data.sceneType;
                StartSun = Math.Max(0, data.theSun);
                usesConveyor = data.convay;
                MaxWave = data.maxWave;
                InitialPlants = data.prePlant.Where(plant => plant != null).Select(plant => new SavePlantData
                {
                    thePlantType = plant.thePlantType,
                    thePlantColumn = plant.theColumn,
                    thePlantRow = plant.theRow
                }).ToArray();
                SpawnZombies = new List<ZombieType>(data.zombiesToAppear);
                PreselectCards = data.usePlant != null ? new List<MixData.PlantType>(data.usePlant) : new List<MixData.PlantType>();
                Config = new BoardConfig
                {
                    gloveSpeed = data.gloveCD,
                    startTip = data.tips
                };
                if (data.convayTimer > 0f) Config.conveyInterval = data.convayTimer;
                if (data.nextWaveInterval > 0f) Config.waveInterval = data.nextWaveInterval;
                if (data.firstWaveCountdown > 0f) Config.firstWaveArrivedTimer = data.firstWaveCountdown;
                if (data.zombieHealthMultiplier > 0f) Config.zombieHealthMultiplier = data.zombieHealthMultiplier;
                if (data.zombieSpeedAdder > 0f) Config.zombieSpeedMultiplier = data.zombieSpeedAdder;
            }

            public override void OnBoardAwake(Board board)
            {
                base.OnBoardAwake(board);
                if (board == null) return;
                board.theSun = StartSun;
                if (!usesConveyor) return;
                board.boardTag.isConvey = true;
                board.boardTag.disableSelectCard = true;
                board.cardBank = false;
            }

            public override void OnBoardStart(Board board)
            {
                // The preview launcher already applies the starting sun and plants synchronously.
                if (board == null || LevelManager.IsPreviewBoard(board)) return;
                board.theSun = StartSun;
                PlaceInitialPlants(board, InitialPlants);
            }
        }

        private sealed class PackagedIZLevel : IZLevelData
        {
            private readonly int id;
            private readonly global::SceneType scene;
            protected override IZlevel Level => (IZlevel)id;
            public override int LevelNumber => id;
            public override global::SceneType SceneType => scene;
            public override int StartSun { get; }
            public override int RedLine => Config.redLineColumn;
            public override IReadOnlyList<SavePlantData> InitialPlants { get; }
            public override List<CollapseRule> Rules { get; set; } = new List<CollapseRule>();

            public PackagedIZLevel(IZDocument data, int id, string name)
            {
                this.id = id;
                scene = (global::SceneType)data.sceneType;
                Name = name;
                StartSun = Math.Max(0, data.theSun);
                InitialPlants = data.plants;
                PreselectCards_zombie = data.zombietTypes.Select(zombie => (ZombieType)zombie).ToList();
                Config = new BoardConfig { izDropCount = data.dropSunPerPlant, redLineColumn = data.redlineColumn, startTip = data.tips };
            }
        }
    }
}
