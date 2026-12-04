using System;
using System.Collections.Generic;
using System.Linq;

namespace GameLevel
{
    public class LevelRegistry
    {
        private readonly List<LevelEntry> entries = new List<LevelEntry>();
        public IReadOnlyList<LevelEntry> Entries => entries;
        public Dictionary<(LevelType, int), LevelData> DynamicLevels { get; } = new Dictionary<(LevelType, int), LevelData>();
        public Dictionary<(LevelType, int), LevelData> PredefinedLevels { get; } = new Dictionary<(LevelType, int), LevelData>();

        public void RegisterEntry(LevelEntry entry)
        {
            if (entry == null) return;
            int index = entries.FindIndex(item => item.Source == entry.Source
                && (item.Data != null && entry.Data != null
                    ? item.Data.LevelType == entry.Data.LevelType && item.LevelNumber == entry.LevelNumber
                    : string.Equals(item.AssetName, entry.AssetName, StringComparison.Ordinal)));
            if (index < 0) entries.Add(entry);
            else entries[index] = entry;
            if (entry.Source == LevelSource.Custom) RegisterDynamicLevel(entry.Data);
            else RegisterPredefinedLevel(entry.Data);
        }

        public void Clear()
        {
            entries.Clear();
            PredefinedLevels.Clear();
            DynamicLevels.Clear();
        }

        internal void ClearDynamic()
        {
            entries.RemoveAll(entry => entry.Source == LevelSource.Custom);
            DynamicLevels.Clear();
        }

        public List<CustomLevelData> GetAllDynamicLevels() => DynamicLevels.Values.OfType<CustomLevelData>().ToList();
        public void RegisterDynamicLevel(LevelData levelData, bool newlevel = false)
        {
            if (levelData != null) DynamicLevels[(levelData.LevelType, levelData.LevelNumber)] = levelData;
        }
        public void RegisterPredefinedLevel(LevelData levelData)
        {
            if (levelData != null) PredefinedLevels[(levelData.LevelType, levelData.LevelNumber)] = levelData;
        }

        internal bool RemoveDynamicLevel(LevelType type, int number)
        {
            entries.RemoveAll(entry => entry.Source == LevelSource.Custom
                && entry.Data != null && entry.Data.LevelType == type && entry.LevelNumber == number);
            return DynamicLevels.Remove((type, number));
        }

        public bool RemoveLevel(LevelType type, int number)
        {
            entries.RemoveAll(entry => entry.Data != null && entry.Data.LevelType == type && entry.LevelNumber == number);
            return DynamicLevels.Remove((type, number)) | PredefinedLevels.Remove((type, number));
        }
        public bool TryGetCurrentLevel(out LevelData levelData) =>
            TryGetLevel((LevelType)GameAPP.theBoardType, GameAPP.theBoardLevel, out levelData);

        public bool TryGetLevel(LevelType type, int number, out LevelData levelData) =>
            DynamicLevels.TryGetValue((type, number), out levelData)
            || PredefinedLevels.TryGetValue((type, number), out levelData);
    }
}
