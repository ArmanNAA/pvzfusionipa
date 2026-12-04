using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace GameLevel
{
    public class LevelSaver
    {
        private readonly LevelRegistry registry;
        private readonly string folder;
        public LevelSaver(LevelRegistry registry) : this(registry, LevelConstants.LevelFolderPath) { }
        public LevelSaver(LevelRegistry registry, string folder)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
            this.folder = folder ?? throw new ArgumentNullException(nameof(folder));
        }

        public void SaveLevel(SerializedLevelData level)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            string assetName = "level" + level.levelNumber;
            string json = JsonUtility.ToJson(level, true);
            if (!LevelLoader.TryRead(json, assetName, LevelSource.Custom, out var entry, out string error))
                throw new InvalidDataException(error);

            Directory.CreateDirectory(folder);
            string destination = Path.Combine(folder, assetName + ".json");
            string temporary = Path.Combine(folder, "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllText(temporary, json, new UTF8Encoding(false));
                if (File.Exists(destination)) File.Replace(temporary, destination, null);
                else File.Move(temporary, destination);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
            registry.RegisterEntry(entry);
        }
    
        private void DeleteOldLevel(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            try
            {
                string backup = path + ".bak";
                File.Copy(path, backup, true);
                File.Delete(path);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LevelSaver] DeleteOldLevel failed: {ex.Message}");
            }
        }

        private void UpdateRegistry(SerializedLevelData serializedLevelData, string filePath)
        {
            if (serializedLevelData == null || registry == null) return;
            string assetName = !string.IsNullOrEmpty(filePath) ? Path.GetFileNameWithoutExtension(filePath) : ("level" + serializedLevelData.levelNumber);
            if (LevelLoader.TryRead(JsonUtility.ToJson(serializedLevelData), assetName, LevelSource.Custom, out var entry, out _))
                registry.RegisterEntry(entry);
        }
}
}
