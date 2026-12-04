using System.IO;
using UnityEngine;

namespace NewPVZ.GameLevel
{
    public static class PlayerSaveDirectory
    {
        public static string GetDirectory(string playerName)
        {
            string safeName = string.IsNullOrWhiteSpace(playerName) ? "Default" : playerName.Trim();
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < invalid.Length; i++)
                safeName = safeName.Replace(invalid[i], '_');
            if (string.IsNullOrWhiteSpace(safeName) || safeName is "." or "..")
                safeName = "Default";
            string root = Application.persistentDataPath;
#if UNITY_EDITOR
            if (Application.isBatchMode)
                root = System.Environment.GetEnvironmentVariable("PORT41_VERIFICATION_ROOT") ?? root;
#endif
            return Path.Combine(root, "NewPvz", safeName);
        }
    }
}
