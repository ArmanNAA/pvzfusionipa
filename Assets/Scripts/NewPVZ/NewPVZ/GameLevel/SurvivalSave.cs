using System;
using System.IO;
using UnityEngine;

namespace NewPVZ.GameLevel
{
    internal sealed class SurvivalSave
    {
        private readonly string directory;

        internal SurvivalSave(string playerDirectory)
        {
            string baseDir = string.IsNullOrWhiteSpace(playerDirectory)
                ? NewPlayerSave.GetPlayerSaveDirectory()
                : playerDirectory;
            directory = Path.Combine(Path.GetFullPath(baseDir), "Saves");
        }

        internal string GetFilePath(Level level)
        {
            return Path.Combine(directory, string.Format("{0}.json", level));
        }

        internal SavedLevelData Read(Level level)
        {
            string path = GetFilePath(level);
            if (!File.Exists(path))
                return null;

            try
            {
                string json = File.ReadAllText(path);
                return JsonConvert.DeserializeObject<SavedLevelData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"读取生存模式存档失败 {path}：{ex.Message}");
                return null;
            }
        }

        internal bool TryWrite(SavedLevelData data)
        {
            if (data == null) return false;
            return NewPlayerSave.TryWriteFile(GetFilePath(data.level), data);
        }

        internal bool TryDelete(Level level)
        {
            string path = GetFilePath(level);
            if (!File.Exists(path))
                return true;

            try
            {
                File.Delete(path);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"删除生存模式存档失败 {path}：{ex.Message}");
                return false;
            }
        }
    }
}
