using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

public static class EnglishLocalizationManager
{
    [Serializable]
    private sealed class ZombieFile
    {
        public List<EvolutionZombieIndex.ZombieInfo> zombies = new List<EvolutionZombieIndex.ZombieInfo>();
    }

    private sealed class RegexRule
    {
        public Regex Pattern;
        public string Replacement;
    }

    private static bool initialized;
    private static readonly Dictionary<int, AlmanacMgr.PlantInfo> plantOverrides = new Dictionary<int, AlmanacMgr.PlantInfo>();
    private static readonly Dictionary<int, EvolutionZombieIndex.ZombieInfo> zombieOverrides = new Dictionary<int, EvolutionZombieIndex.ZombieInfo>();
    private static readonly Dictionary<string, string> detailOverrides = new Dictionary<string, string>(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> exactStrings = new Dictionary<string, string>(StringComparer.Ordinal);
    private static readonly List<RegexRule> regexRules = new List<RegexRule>();
    private static readonly Dictionary<string, string> translationCache = new Dictionary<string, string>(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> textureFilePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Texture2D> loadedTextures = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);

    private static readonly Regex PlaceholderRegex = new Regex(@"\{(\d+)\}", RegexOptions.Compiled);
    private static readonly Regex TemplateValueRegex = new Regex(@"\{[a-zA-Z0-9_]+\}", RegexOptions.Compiled);

    public static bool Enabled { get; set; } = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        initialized = false;
        plantOverrides.Clear();
        zombieOverrides.Clear();
        detailOverrides.Clear();
        exactStrings.Clear();
        regexRules.Clear();
        translationCache.Clear();
        textureFilePaths.Clear();
        loadedTextures.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void EnsureInitialized()
    {
        if (initialized)
        {
            return;
        }
        initialized = true;

        string root = Path.Combine(Application.streamingAssetsPath, "Localization", "English");
        if (!Directory.Exists(root))
        {
            Debug.LogWarning($"[EnglishLocalization] Localization folder not found at: {root}");
            return;
        }

        LoadPlantOverrides(Path.Combine(root, "Almanac", "LawnStringsTranslate.json"));
        LoadZombieOverrides(Path.Combine(root, "Almanac", "ZombieStringsTranslate.json"));
        LoadFlatDictionary(Path.Combine(root, "Almanac", "DetailStringsTranslate.json"), detailOverrides);

        LoadFlatDictionary(Path.Combine(root, "Strings", "translation_strings.json"), exactStrings);
        LoadFlatDictionary(Path.Combine(root, "Strings", "customlevel_strings.json"), exactStrings);
        LoadFlatDictionary(Path.Combine(root, "Strings", "tips_fs.json"), exactStrings);
        LoadFlatDictionary(Path.Combine(root, "Strings", "tips_iz.json"), exactStrings);
        LoadAbyssBuffs(Path.Combine(root, "Strings", "abyss_buffs.json"));

        LoadRegexRules(Path.Combine(root, "Strings", "translation_regexs.json"));
        LoadRegexRules(Path.Combine(root, "Strings", "customlevel_regexs.json"));

        IndexTextures(Path.Combine(root, "Textures"));

        Debug.Log($"[EnglishLocalization] Loaded {plantOverrides.Count} plants, {zombieOverrides.Count} zombies, {detailOverrides.Count} details, {exactStrings.Count} strings, {regexRules.Count} regex rules, {textureFilePaths.Count} textures.");
    }

    public static bool TryGetPlant(int seedType, out AlmanacMgr.PlantInfo info)
    {
        EnsureInitialized();
        if (!Enabled)
        {
            info = null;
            return false;
        }
        return plantOverrides.TryGetValue(seedType, out info);
    }

    public static bool TryGetZombie(int zombieType, out EvolutionZombieIndex.ZombieInfo info)
    {
        EnsureInitialized();
        if (!Enabled)
        {
            info = null;
            return false;
        }
        return zombieOverrides.TryGetValue(zombieType, out info);
    }

    public static bool TryGetDetailText(string chineseTitle, out string englishText)
    {
        EnsureInitialized();
        if (!Enabled || string.IsNullOrEmpty(chineseTitle))
        {
            englishText = null;
            return false;
        }
        return detailOverrides.TryGetValue(chineseTitle, out englishText);
    }

    public static bool TryGetTexture(string textureName, out Texture2D texture)
    {
        EnsureInitialized();
        texture = null;
        if (!Enabled || string.IsNullOrEmpty(textureName))
        {
            return false;
        }

        if (loadedTextures.TryGetValue(textureName, out texture))
        {
            return texture != null;
        }

        if (!textureFilePaths.TryGetValue(textureName, out string fullPath) || !File.Exists(fullPath))
        {
            loadedTextures[textureName] = null;
            return false;
        }

        try
        {
            byte[] bytes = File.ReadAllBytes(fullPath);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.name = textureName;
            if (tex.LoadImage(bytes, false))
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                loadedTextures[textureName] = tex;
                texture = tex;
                return true;
            }
            UnityEngine.Object.Destroy(tex);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[EnglishLocalization] Failed to load texture {textureName}: {ex.Message}");
        }

        loadedTextures[textureName] = null;
        return false;
    }

    public static string Translate(string input)
    {
        if (!Enabled || string.IsNullOrEmpty(input))
        {
            return input;
        }

        EnsureInitialized();

        if (!ContainsCjk(input))
        {
            return input;
        }

        if (translationCache.TryGetValue(input, out string cached))
        {
            return cached;
        }

        string result = TranslateInternal(input, 0);
        if (translationCache.Count > 16384)
        {
            translationCache.Clear();
        }
        translationCache[input] = result;
        return result;
    }

    private static string TranslateInternal(string input, int depth)
    {
        if (string.IsNullOrEmpty(input) || !ContainsCjk(input) || depth > 2)
        {
            return input;
        }

        if (exactStrings.TryGetValue(input, out string exact))
        {
            return exact;
        }

        string normalized = input.Replace("\r\n", "\n");
        if (normalized != input && exactStrings.TryGetValue(normalized, out exact))
        {
            return exact;
        }

        string trimmed = normalized.Trim();
        if (trimmed.Length > 0 && trimmed != normalized && exactStrings.TryGetValue(trimmed, out exact))
        {
            return exact;
        }

        string current = normalized;
        for (int i = 0; i < regexRules.Count; i++)
        {
            RegexRule rule = regexRules[i];
            Match match = rule.Pattern.Match(current);
            if (!match.Success)
            {
                continue;
            }

            string replaced = rule.Pattern.Replace(current, m =>
            {
                return PlaceholderRegex.Replace(rule.Replacement, pm =>
                {
                    if (int.TryParse(pm.Groups[1].Value, out int idx))
                    {
                        int groupIndex = idx + 1;
                        if (groupIndex < m.Groups.Count)
                        {
                            string captured = m.Groups[groupIndex].Value;
                            if (ContainsCjk(captured))
                            {
                                captured = TranslateInternal(captured, depth + 1);
                            }
                            return captured;
                        }
                    }
                    return pm.Value;
                });
            });

            if (replaced != current)
            {
                current = replaced;
                if (!ContainsCjk(current))
                {
                    return current;
                }
            }
        }

        // Line-by-line fallback for multi-line labels where each line exists in exactStrings
        if (current.IndexOf('\n') >= 0 && ContainsCjk(current))
        {
            string[] lines = current.Split('\n');
            bool anyChanged = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrEmpty(line) || !ContainsCjk(line))
                {
                    continue;
                }
                string trLine = TranslateInternal(line, depth + 1);
                if (trLine != line)
                {
                    lines[i] = trLine;
                    anyChanged = true;
                }
            }
            if (anyChanged)
            {
                current = string.Join("\n", lines);
            }
        }

        return current;
    }

    public static bool ContainsCjk(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if ((c >= '\u4E00' && c <= '\u9FFF') || (c >= '\u3400' && c <= '\u4DBF'))
            {
                return true;
            }
        }
        return false;
    }

    private static void LoadPlantOverrides(string path)
    {
        if (!File.Exists(path)) return;
        try
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            AlmanacMgr.PlantData data = JsonUtility.FromJson<AlmanacMgr.PlantData>(json);
            if (data?.plants == null) return;
            foreach (AlmanacMgr.PlantInfo entry in data.plants)
            {
                if (entry != null && !plantOverrides.ContainsKey(entry.seedType))
                {
                    plantOverrides.Add(entry.seedType, entry);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[EnglishLocalization] Failed to load plant overrides: {ex.Message}");
        }
    }

    private static void LoadZombieOverrides(string path)
    {
        if (!File.Exists(path)) return;
        try
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            ZombieFile data = JsonUtility.FromJson<ZombieFile>(json);
            if (data?.zombies == null) return;
            foreach (EvolutionZombieIndex.ZombieInfo entry in data.zombies)
            {
                if (entry != null && !zombieOverrides.ContainsKey(entry.theZombieType))
                {
                    zombieOverrides.Add(entry.theZombieType, entry);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[EnglishLocalization] Failed to load zombie overrides: {ex.Message}");
        }
    }

    private static void LoadAbyssBuffs(string path)
    {
        if (!File.Exists(path)) return;
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        LoadFlatDictionary(path, map);
        foreach (KeyValuePair<string, string> kv in map)
        {
            if (string.IsNullOrEmpty(kv.Key) || kv.Key.StartsWith("-------", StringComparison.Ordinal))
            {
                continue;
            }
            if (TemplateValueRegex.IsMatch(kv.Key))
            {
                int groupIdx = 0;
                string pattern = "^" + Regex.Escape(kv.Key);
                pattern = Regex.Replace(pattern, @"\\\{[a-zA-Z0-9_]+\\\}", _ => "([+-]?\\d+(?:\\.\\d+)?)");
                string replacement = TemplateValueRegex.Replace(kv.Value, _ => "{" + (groupIdx++) + "}");
                AddRegexRule(pattern, replacement);
            }
            else if (!exactStrings.ContainsKey(kv.Key))
            {
                exactStrings[kv.Key] = kv.Value;
            }
        }
    }

    private static void LoadRegexRules(string path)
    {
        if (!File.Exists(path)) return;
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        LoadFlatDictionary(path, map);
        foreach (KeyValuePair<string, string> kv in map)
        {
            if (string.IsNullOrEmpty(kv.Key) || kv.Key.StartsWith("-------", StringComparison.Ordinal))
            {
                continue;
            }
            AddRegexRule(kv.Key, kv.Value);
        }
    }

    private static void AddRegexRule(string pattern, string replacement)
    {
        try
        {
            regexRules.Add(new RegexRule
            {
                Pattern = new Regex(pattern, RegexOptions.Compiled | RegexOptions.Multiline),
                Replacement = replacement ?? string.Empty
            });
        }
        catch (ArgumentException)
        {
            // Ignore malformed regex entries so startup never fails
        }
    }

    private static void IndexTextures(string rootDir)
    {
        if (!Directory.Exists(rootDir)) return;
        try
        {
            foreach (string file in Directory.GetFiles(rootDir, "*.png", SearchOption.AllDirectories))
            {
                string key = Path.GetFileNameWithoutExtension(file);
                if (!string.IsNullOrEmpty(key) && !textureFilePaths.ContainsKey(key))
                {
                    textureFilePaths[key] = file;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[EnglishLocalization] Failed to index textures: {ex.Message}");
        }
    }

    private static void LoadFlatDictionary(string path, Dictionary<string, string> target)
    {
        if (!File.Exists(path)) return;
        try
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            ParseFlatStringObject(json, target);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[EnglishLocalization] Failed to parse {Path.GetFileName(path)}: {ex.Message}");
        }
    }

    /// <summary>
    /// Minimal RFC-8259 flat JSON string-object parser with zero external dependencies (IL2CPP safe).
    /// </summary>
    private static void ParseFlatStringObject(string json, Dictionary<string, string> target)
    {
        if (string.IsNullOrEmpty(json)) return;
        int i = 0;
        int len = json.Length;
        SkipWhitespace(json, ref i, len);
        if (i >= len || json[i] != '{') return;
        i++;

        while (i < len)
        {
            SkipWhitespace(json, ref i, len);
            if (i >= len || json[i] == '}') break;
            if (json[i] == ',') { i++; continue; }
            if (json[i] != '"') break;

            string key = ReadJsonString(json, ref i, len);
            SkipWhitespace(json, ref i, len);
            if (i >= len || json[i] != ':') break;
            i++;
            SkipWhitespace(json, ref i, len);
            if (i >= len) break;

            if (json[i] == '"')
            {
                string value = ReadJsonString(json, ref i, len);
                if (!string.IsNullOrEmpty(key) && !key.StartsWith("-------", StringComparison.Ordinal))
                {
                    target[key] = value;
                }
            }
            else
            {
                SkipJsonValue(json, ref i, len);
            }
        }
    }

    private static void SkipWhitespace(string s, ref int i, int len)
    {
        while (i < len)
        {
            char c = s[i];
            if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == '\uFEFF') i++;
            else break;
        }
    }

    private static string ReadJsonString(string s, ref int i, int len)
    {
        if (i >= len || s[i] != '"') return string.Empty;
        i++;
        var sb = new StringBuilder();
        while (i < len)
        {
            char c = s[i++];
            if (c == '"') return sb.ToString();
            if (c == '\\' && i < len)
            {
                char esc = s[i++];
                switch (esc)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 <= len && int.TryParse(s.Substring(i, 4), System.Globalization.NumberStyles.HexNumber, null, out int code))
                        {
                            sb.Append((char)code);
                            i += 4;
                        }
                        break;
                    default: sb.Append(esc); break;
                }
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    private static void SkipJsonValue(string s, ref int i, int len)
    {
        if (i >= len) return;
        char c = s[i];
        if (c == '{' || c == '[')
        {
            int depth = 0;
            bool inStr = false;
            while (i < len)
            {
                char ch = s[i++];
                if (inStr)
                {
                    if (ch == '\\' && i < len) i++;
                    else if (ch == '"') inStr = false;
                }
                else
                {
                    if (ch == '"') inStr = true;
                    else if (ch == '{' || ch == '[') depth++;
                    else if (ch == '}' || ch == ']')
                    {
                        depth--;
                        if (depth <= 0) break;
                    }
                }
            }
        }
        else
        {
            while (i < len && s[i] != ',' && s[i] != '}') i++;
        }
    }
}
