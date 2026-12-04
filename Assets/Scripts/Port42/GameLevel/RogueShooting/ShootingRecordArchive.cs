using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace GameLevel.RogueShooting
{
    internal sealed class ShootingRecordArchive
    {
        [Serializable]
        private sealed class SavedRecords
        {
            public SavedRecords() { }
            public List<ShootingRecord> records = new List<ShootingRecord>();
        }

        private const int capacity = 10;
        private const string archiveFile = "shootingRecords.json";
        private const string legacyFile = "shootingRecord.json";
        private static readonly object fileGate = new object();
        private readonly AtomicJsonSaveStore store;
        private readonly string previousDirectory;
        private SavedRecords snapshot;

        internal IReadOnlyList<ShootingRecord> Records
        {
            get
            {
                lock (fileGate) return (snapshot ??= Load()).records.AsReadOnly();
            }
        }

        internal ShootingRecordArchive(string directory, string previousPlayerName)
        {
            store = new AtomicJsonSaveStore(directory);
            // Older builds passed the display name as a relative directory.
            if (!string.IsNullOrWhiteSpace(previousPlayerName) && previousPlayerName == Path.GetFileName(previousPlayerName)
                && previousPlayerName is not ("." or "..") && !previousPlayerName.Contains("\\"))
            {
                string path = Path.GetFullPath(previousPlayerName);
                if (!string.Equals(path, store.DirectoryPath, StringComparison.Ordinal))
                    previousDirectory = path;
            }
        }

        internal bool Add(ShootingRecord record)
        {
            if (!PrepareRecord(record)) return false;

            lock (fileGate)
            {
                SavedRecords data = Load();
                data.records.Insert(0, record);
                if (data.records.Count > capacity)
                    data.records.RemoveRange(capacity, data.records.Count - capacity);
                return Save(data);
            }
        }

        internal bool Delete(ShootingRecord record)
        {
            lock (fileGate)
            {
                int index = snapshot?.records.IndexOf(record) ?? -1;
                if (index < 0) return false;

                SavedRecords fresh = Load();
                if (JsonUtility.ToJson(snapshot) != JsonUtility.ToJson(fresh))
                {
                    snapshot = fresh;
                    return false;
                }

                fresh.records.RemoveAt(index);
                return Save(fresh);
            }
        }

        private SavedRecords Load()
        {
            SavedRecords saved = TryRead(Path.Combine(store.DirectoryPath, archiveFile), ReadArchive);
            if (saved != null) return saved;

            ShootingRecord legacy = TryRead(Path.Combine(store.DirectoryPath, legacyFile), ReadLegacy);
            if (legacy == null && previousDirectory != null)
            {
                saved = TryRead(Path.Combine(previousDirectory, archiveFile), ReadArchive);
                if (saved == null)
                    legacy = TryRead(Path.Combine(previousDirectory, legacyFile), ReadLegacy);
            }

            if (legacy != null)
            {
                saved = new SavedRecords();
                saved.records.Add(legacy);
            }
            if (saved != null) store.TrySave(archiveFile, saved);
            return saved ?? new SavedRecords();
        }

        private static bool PrepareRecord(ShootingRecord record)
        {
            if (record == null || (int)record.basicPlant == -1)
            {
                return false;
            }

            if (!Enum.IsDefined(typeof(PlantType), record.basicPlant))
            {
                return false;
            }

            if (record.movings == null)
            {
                record.movings = new List<RecordMoving>();
            }
            if (record.buffs == null)
            {
                record.buffs = new List<RecordBuff>();
            }
            if (record.recordUpgrades == null)
            {
                record.recordUpgrades = new List<RecordUpgrade>();
            }

            record.movings.RemoveAll(m => m == null);
            record.buffs.RemoveAll(b => b == null || string.IsNullOrEmpty(b.name));
            record.recordUpgrades.RemoveAll(u => u == null);
            return true;
        }

        private static SavedRecords ReadArchive(string json)
        {
            if (!JsonObjectSyntax.IsValid(json))
            {
                return null;
            }

            SavedRecords parsed = JsonUtility.FromJson<SavedRecords>(json);
            if (parsed == null || parsed.records == null)
            {
                return null;
            }

            parsed.records.RemoveAll(r => !PrepareRecord(r));
            if (parsed.records.Count > capacity)
            {
                parsed.records.RemoveRange(capacity, parsed.records.Count - capacity);
            }

            return parsed;
        }

        private static ShootingRecord ReadLegacy(string json)
        {
            if (!JsonObjectSyntax.IsValid(json))
            {
                return null;
            }

            var record = new ShootingRecord
            {
                basicPlant = (PlantType)(-1)
            };
            JsonUtility.FromJsonOverwrite(json, record);
            return PrepareRecord(record) ? record : null;
        }

        private static T TryRead<T>(string primary, Func<string, T> parse) where T : class
        {
            string[] candidates = { primary, primary + ".bak" };
            for (int i = 0; i < candidates.Length; i++)
            {
                string candidate = candidates[i];
                if (!File.Exists(candidate))
                {
                    continue;
                }

                try
                {
                    string json = File.ReadAllText(candidate);
                    T parsed = parse(json);
                    if (parsed != null)
                    {
                        return parsed;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[ShootingRecordArchive] Failed reading {candidate}: {ex.Message}");
                }
            }

            return null;
        }

        private bool Save(SavedRecords updated)
        {
            if (!store.TrySave(archiveFile, updated)) return false;
            snapshot = updated;
            return true;
        }
    }
}
