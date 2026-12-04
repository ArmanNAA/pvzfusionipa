using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

public enum JsonSaveSource
{
    Missing,
    Primary,
    Backup,
    DefaultAfterCorruption
}

/// <summary>Stores Unity DTOs in a local directory with a last-known-good backup.</summary>
public sealed class AtomicJsonSaveStore
{
    private enum FileState { Missing, Valid, Invalid }

    private static readonly object FileGate = new object();
    private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);
    private readonly Action<string> warn;
    private readonly System.Collections.Generic.HashSet<string> reported = new System.Collections.Generic.HashSet<string>();

    public AtomicJsonSaveStore(string directory, Action<string> warning = null)
    {
        DirectoryPath = Path.GetFullPath(directory);
        warn = warning ?? (message => Debug.LogWarning(message));
    }

    public string DirectoryPath { get; }

    public string FilePath(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName != Path.GetFileName(fileName)
            || fileName.Contains("\\") || !fileName.EndsWith(".json", StringComparison.Ordinal))
            throw new ArgumentException("Expected a local JSON file name.", nameof(fileName));
        return Path.Combine(DirectoryPath, fileName);
    }

    public T Load<T>(string fileName) where T : class, new() => Load<T>(fileName, out _);

    public T Load<T>(string fileName, out JsonSaveSource source) where T : class, new()
    {
        string path = FilePath(fileName);
        lock (FileGate)
        {
            var main = Read<T>(path, out var value, out _);
            if (main == FileState.Valid)
            {
                source = JsonSaveSource.Primary;
                reported.Remove(fileName);
                return value;
            }

            var backup = Read<T>(path + ".bak", out value, out _);
            if (backup == FileState.Valid)
            {
                source = JsonSaveSource.Backup;
                WarnOnce(fileName, "using the last valid backup");
                return value;
            }

            source = main == FileState.Missing && backup == FileState.Missing
                ? JsonSaveSource.Missing : JsonSaveSource.DefaultAfterCorruption;
            if (source == JsonSaveSource.DefaultAfterCorruption)
                WarnOnce(fileName, "no valid save or backup found, loading defaults");
            return new T();
        }
    }

    public bool TrySave<T>(string fileName, T value, bool preservePrevious = true) where T : class, new()
    {
        if (value == null) return false;
        string path = FilePath(fileName);
        string staged = path + ".tmp";
        string backup = path + ".bak";
        string stagedBackup = backup + ".tmp";

        lock (FileGate)
        {
            try
            {
                string json = JsonUtility.ToJson(value);
                if (!TryDecode<T>(json, out _))
                    throw new InvalidDataException("The serialized JSON could not be read back.");

                var current = Read<T>(path, out _, out string currentJson);
                if (preservePrevious && current == FileState.Valid && currentJson == json) return true;
                Directory.CreateDirectory(DirectoryPath);
                Stage<T>(staged, json);
                // A deliberate reset also replaces its recovery copy. Otherwise
                // the next read after corruption could revive an abandoned run.
                if (!preservePrevious || current == FileState.Valid)
                {
                    Stage<T>(stagedBackup, preservePrevious ? currentJson : json);
                    Replace(stagedBackup, backup);
                }
                Replace(staged, path);
                reported.Remove(fileName);
                return true;
            }
            catch (Exception error) when (IsSaveException(error))
            {
                WarnOnce(fileName, "save could not be completed (" + error.GetType().Name + ")");
                return false;
            }
            finally
            {
                RemoveTemporary(staged);
                RemoveTemporary(stagedBackup);
            }
        }
    }

    private static FileState Read<T>(string path, out T value, out string json) where T : class, new()
    {
        value = null;
        json = null;
        try
        {
            if (!File.Exists(path)) return FileState.Missing;
            byte[] bytes = File.ReadAllBytes(path);
            int start = bytes.Length >= 3 && bytes[0] == 239 && bytes[1] == 187 && bytes[2] == 191 ? 3 : 0;
            json = StrictUtf8.GetString(bytes, start, bytes.Length - start);
            return TryDecode(json, out value) ? FileState.Valid : FileState.Invalid;
        }
        catch (Exception error) when (IsSaveException(error))
        {
            return FileState.Invalid;
        }
    }

    private static bool TryDecode<T>(string json, out T value) where T : class, new()
    {
        value = null;
        if (!JsonObjectSyntax.IsValid(json)) return false;
        value = new T();
        JsonUtility.FromJsonOverwrite(json, value);
        return true;
    }

    private static void Stage<T>(string path, string json) where T : class, new()
    {
        byte[] bytes = StrictUtf8.GetBytes(json);
        using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }
        if (Read<T>(path, out _, out string stagedJson) != FileState.Valid || json != stagedJson)
            throw new InvalidDataException("The staged save failed read-back validation.");
    }

    private static void Replace(string source, string destination)
    {
#if UNITY_IOS && !UNITY_EDITOR
        // On iOS both files are siblings on the same APFS volume. POSIX rename atomically replaces the target.
        int error = Rename(source, destination);
        if (error != 0)
            throw new IOException("Atomic rename failed with errno " + error);
#else
        if (File.Exists(destination)) File.Replace(source, destination, null);
        else File.Move(source, destination);
#endif
    }

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal", EntryPoint = "Port41AtomicRename")]
    private static extern int Rename([MarshalAs(UnmanagedType.LPUTF8Str)] string source, [MarshalAs(UnmanagedType.LPUTF8Str)] string destination);
#endif

    private static void RemoveTemporary(string path)
    {
        try { File.Delete(path); }
        catch (Exception error) when (IsSaveException(error)) { }
    }

    private static bool IsSaveException(Exception error) => error is IOException || error is UnauthorizedAccessException
        || error is ArgumentException || error is InvalidOperationException || error is NotSupportedException
        || error is System.Security.SecurityException;

    private void WarnOnce(string name, string issue)
    {
        if (reported.Add(name)) warn($"[Evolution Save] {name} — {issue}.");
    }
}
