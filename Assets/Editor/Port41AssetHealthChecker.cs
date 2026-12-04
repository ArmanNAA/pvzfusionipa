using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Rendering;
using UnityEngine;

public static class Port41AssetHealthChecker
{
    private const string EvolutionRoot = "Assets/Resources/Port41";
    private const string FinalEvolutionRoot = "Assets/Port41Assets_M16";

    private static readonly string[] ResourceRoots =
    {
        "Assets/Resources/plants",
        "Assets/Resources/zombies",
        "Assets/Resources/bullet",
        "Assets/Resources/ui",
        "Assets/Resources/particle",
        "Assets/Resources/griditem",
        "Assets/Resources/mower",
        "Assets/Resources/board",
        "Assets/Resources/shaders",
        "Assets/Resources/background",
        "Assets/Resources/custommap",
        "Assets/Resources/items",
        "Assets/Resources/fonts",
        "Assets/Resources/garden",
        "Assets/Resources/minipet",
        "Assets/Resources/playerprefabs",
        "Assets/Resources/fruitninja",
        "Assets/Resources/jigsaw",
        "Assets/Resources/zuma",
        "Assets/Resources/reanim",
        "Assets/Resources/zombieimage",
        "Assets/Resources/image",
        "Assets/Resources/gameentity",
        "Assets/Resources/second",
        "Assets/Resources/plot",
        "Assets/Resources/grid",
        EvolutionRoot,
        FinalEvolutionRoot
    };

    private static readonly Regex BuiltInMaterialShader = new Regex(
        @"^\s*m_Shader:\s*\{\s*fileID:\s*(?:211|10720|10752)\s*,\s*guid:\s*0000000000000000f000000000000000\b",
        RegexOptions.CultureInvariant);

    [Serializable]
    private sealed class AssetFinding
    {
        public string severity;
        public string code;
        public string assetPath;
        public string location;
        public string message;
    }

    [Serializable]
    private sealed class HealthReport
    {
        public string checkedAtUtc;
        public string unityVersion;
        public string buildTarget;
        public string result;
        public string[] resourceRoots;
        public int prefabs;
        public int port41Prefabs;
        public int port41MissingScriptSlots;
        public int port41Materials;
        public int port41ShaderFindings;
        public int materials;
        public int shaders;
        public int animatorControllers;
        public int tmpTextComponents;
        public int tmpFontAssets;
        public int errors;
        public int warnings;
        public List<AssetFinding> findings = new List<AssetFinding>();

        public void Add(string severity, string code, string path, string location, string message)
        {
            findings.Add(new AssetFinding
            {
                severity = severity,
                code = code,
                assetPath = path,
                location = location,
                message = message
            });

            if (severity == "error")
                errors++;
            else
                warnings++;
        }
    }

    public static void ValidateAllAssets()
    {
        string reportPath = Port41VerificationPaths.Artifact("asset_health_report.json");
        var report = new HealthReport
        {
            checkedAtUtc = DateTime.UtcNow.ToString("O"),
            unityVersion = Application.unityVersion,
            buildTarget = EditorUserBuildSettings.activeBuildTarget.ToString(),
            resourceRoots = ResourceRoots
        };

        int exitCode = 0;
        try
        {
            Scan(report);
            report.result = report.findings.Count == 0 ? "clean" : "findings";
        }
        catch (Exception ex)
        {
            report.result = "scan_failed";
            report.Add("error", "scan_failed", "", "", ex.ToString());
            Debug.LogError($"[Port41AssetHealthChecker] Scan failed: {ex}");
            exitCode = 1;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, JsonUtility.ToJson(report, true) + Environment.NewLine);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Port41AssetHealthChecker] Failed to write {reportPath}: {ex}");
            exitCode = 1;
        }

        Debug.Log($"[Port41AssetHealthChecker] {report.result}: {report.prefabs} prefabs, " +
            $"{report.materials} materials, {report.shaders} shaders, {report.animatorControllers} controllers, " +
            $"{report.tmpFontAssets} font assets, {report.errors} errors and {report.warnings} warnings. {reportPath}");

        if (report.errors > 0)
            exitCode = 1;

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
        else if (exitCode != 0)
            throw new InvalidOperationException("The asset health scan failed. See the Unity console.");
    }

    private static void Scan(HealthReport report)
    {
        foreach (string root in ResourceRoots)
        {
            if (!AssetDatabase.IsValidFolder(root))
                throw new DirectoryNotFoundException($"Required resource folder is missing: {root}");
        }

        string[] projectAssets = AssetDatabase.GetAllAssetPaths()
            .Where(path => path.StartsWith("Assets/", StringComparison.Ordinal)).ToArray();
        string[] scopedPaths = projectAssets
            .Where(path => ResourceRoots.Any(root => path.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase)))
            .OrderBy(path => path, StringComparer.Ordinal).ToArray();
        string[] prefabPaths = scopedPaths.Where(path => HasExtension(path, ".prefab")).ToArray();
        if (prefabPaths.Length == 0)
            throw new InvalidDataException("No prefabs were found in the required resource folders.");

        var materials = new HashSet<Material>();
        var evolutionMaterials = new HashSet<Material>();
        var controllers = new HashSet<RuntimeAnimatorController>();
        var fonts = new HashSet<TMP_FontAsset>();
        var globalFonts = GetGlobalFonts(report, out TMP_FontAsset defaultFont);

        string[] scanPaths = prefabPaths.Concat(scopedPaths.Where(path =>
            HasExtension(path, ".mat") || HasExtension(path, ".controller") || HasExtension(path, ".overrideController")
            || (path.StartsWith("Assets/Resources/fonts/", StringComparison.OrdinalIgnoreCase) && HasExtension(path, ".asset"))))
            .ToArray();
        string[] evolutionPaths = scanPaths.Where(IsEvolutionAsset).ToArray();
        var evolutionDependencies = new HashSet<string>(
            AssetDatabase.GetDependencies(evolutionPaths, true).Concat(evolutionPaths), StringComparer.Ordinal);
        string[] dependencies = AssetDatabase.GetDependencies(scanPaths, true);
        foreach (string path in scanPaths.Concat(dependencies).Distinct().OrderBy(path => path, StringComparer.Ordinal))
        {
            if (HasExtension(path, ".mat"))
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                AddImportedAsset(material, path, materials, report);
                if (material != null && evolutionDependencies.Contains(path))
                    evolutionMaterials.Add(material);
            }
            else if (HasExtension(path, ".controller") || HasExtension(path, ".overrideController"))
                AddImportedAsset(AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path), path, controllers, report);
            else if (AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(TMP_FontAsset)
                || (path.StartsWith("Assets/Resources/fonts/", StringComparison.OrdinalIgnoreCase) && HasExtension(path, ".asset")))
                AddImportedAsset(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path), path, fonts, report);
        }

        var fallbackStatus = new Dictionary<TMP_FontAsset, bool>();
        bool globalFallbackIsDynamic = HasDynamicFont(globalFonts.Append(defaultFont));
        foreach (string path in prefabPaths)
        {
            report.prefabs++;
            bool evolution = IsEvolutionAsset(path);
            if (evolution)
                report.port41Prefabs++;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                report.Add("error", "prefab_not_imported", path, "", "Unity could not load the prefab.");
                continue;
            }

            foreach (Transform node in prefab.GetComponentsInChildren<Transform>(true))
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject);
                if (evolution)
                    report.port41MissingScriptSlots += missing;
                if (missing > 0)
                    report.Add("error", "missing_script", path, HierarchyPath(node), $"{missing} missing MonoBehaviour script(s).");
            }
            foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null)
                        continue;
                    materials.Add(material);
                    if (evolution)
                        evolutionMaterials.Add(material);
                }
            }
            foreach (Animator animator in prefab.GetComponentsInChildren<Animator>(true))
            {
                RuntimeAnimatorController controller = animator.runtimeAnimatorController;
                if (controller == null)
                    report.Add("warning", "animator_without_controller", path, HierarchyPath(animator.transform),
                        "No Animator controller is assigned in the prefab. Check for a runtime assignment.");
                else
                    controllers.Add(controller);
            }
            foreach (TMP_Text text in prefab.GetComponentsInChildren<TMP_Text>(true))
            {
                report.tmpTextComponents++;
                TMP_FontAsset font = text.font;
                if (font == null)
                {
                    report.Add("warning", "tmp_font_unassigned", path, HierarchyPath(text.transform),
                        defaultFont == null ? "No local or global default font is assigned." : "The text uses the global default font.");
                }
                else
                {
                    fonts.Add(font);
                    if (!fallbackStatus.TryGetValue(font, out bool hasDynamicFont))
                    {
                        hasDynamicFont = HasDynamicFont(new[] { font });
                        fallbackStatus.Add(font, hasDynamicFont);
                    }
                    if (!hasDynamicFont && !globalFallbackIsDynamic)
                        report.Add("warning", "tmp_dynamic_fallback_missing", path, HierarchyPath(text.transform),
                            $"Font '{font.name}' has no usable dynamic fallback in its chain or in TMP Settings.");
                }

                Material material = text.fontSharedMaterial;
                if (material != null)
                {
                    materials.Add(material);
                    if (evolution)
                        evolutionMaterials.Add(material);
                }
            }
        }

        if (!globalFallbackIsDynamic)
            report.Add("warning", "tmp_global_dynamic_fallback_missing", "", "TMP Settings",
                "No global default or fallback chain leads to a Dynamic TMP font with a source font file.");

        var allFonts = new HashSet<TMP_FontAsset>();
        foreach (TMP_FontAsset font in VisitFontChain(fonts.Concat(globalFonts).Append(defaultFont)))
        {
            allFonts.Add(font);
            if (font.atlasPopulationMode == AtlasPopulationMode.Dynamic && font.sourceFontFile == null)
                report.Add("warning", "tmp_dynamic_font_source_missing", AssetDatabase.GetAssetPath(font), font.name,
                    "This Dynamic TMP font has no source font file.");
            if (font.fallbackFontAssetTable != null && font.fallbackFontAssetTable.Any(fallback => fallback == null))
                report.Add("warning", "tmp_font_fallback_null", AssetDatabase.GetAssetPath(font), font.name,
                    "The font's fallback list contains an empty or missing reference.");
            if (font.material != null)
                materials.Add(font.material);
        }

        report.tmpFontAssets = allFonts.Count;
        ScanMaterialsAndShaders(projectAssets, materials, evolutionMaterials, report);
        ScanControllers(controllers, report);
    }

    private static void AddImportedAsset<T>(T asset, string path, HashSet<T> set, HealthReport report)
        where T : UnityEngine.Object
    {
        if (asset != null)
            set.Add(asset);
        else
            report.Add("error", "asset_not_imported", path, "", $"Unity could not load the {typeof(T).Name} asset.");
    }

    private static IEnumerable<TMP_FontAsset> GetGlobalFonts(HealthReport report, out TMP_FontAsset defaultFont)
    {
        const string settingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        defaultFont = null;
        var fonts = new List<TMP_FontAsset>();
        TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(settingsPath);
        if (settings == null)
        {
            report.Add("warning", "tmp_settings_missing", settingsPath, "", "The project TMP Settings asset was not found.");
            return fonts;
        }

        using var settingsObject = new SerializedObject(settings);
        SerializedProperty defaultProperty = settingsObject.FindProperty("m_defaultFontAsset");
        SerializedProperty fallbackProperty = settingsObject.FindProperty("m_fallbackFontAssets");
        if (defaultProperty == null || fallbackProperty == null || !fallbackProperty.isArray)
            throw new InvalidDataException("TMP Settings default font or fallback fields could not be read.");

        defaultFont = defaultProperty.objectReferenceValue as TMP_FontAsset;
        for (int i = 0; i < fallbackProperty.arraySize; i++)
        {
            var font = fallbackProperty.GetArrayElementAtIndex(i).objectReferenceValue as TMP_FontAsset;
            if (font == null)
                report.Add("warning", "tmp_global_fallback_null", settingsPath, $"fallback[{i}]",
                    "The global fallback list contains an empty or missing reference.");
            else
                fonts.Add(font);
        }
        return fonts;
    }

    private static bool HasDynamicFont(IEnumerable<TMP_FontAsset> fonts)
    {
        return VisitFontChain(fonts).Any(font => font.atlasPopulationMode == AtlasPopulationMode.Dynamic &&
                                               font.sourceFontFile != null);
    }

    private static IEnumerable<TMP_FontAsset> VisitFontChain(IEnumerable<TMP_FontAsset> fonts)
    {
        var visited = new HashSet<TMP_FontAsset>();
        var pending = new Queue<TMP_FontAsset>(fonts);
        while (pending.Count > 0)
        {
            TMP_FontAsset font = pending.Dequeue();
            if (font == null || !visited.Add(font))
                continue;

            yield return font;
            if (font.fallbackFontAssetTable != null)
            {
                foreach (TMP_FontAsset fallback in font.fallbackFontAssetTable)
                    pending.Enqueue(fallback);
            }
        }
    }

    private static void ScanMaterialsAndShaders(string[] projectAssets, HashSet<Material> materials,
        HashSet<Material> evolutionMaterials, HealthReport report)
    {
        report.materials = materials.Count;
        report.port41Materials = evolutionMaterials.Count;
        var shaders = new HashSet<Shader>();
        var placeholderPaths = new HashSet<string>(StringComparer.Ordinal);
        foreach (string path in projectAssets.OrderBy(path => path, StringComparer.Ordinal))
        {
            if (HasExtension(path, ".mat"))
            {
                if (ReferencesOldBuiltInShader(path))
                    AddShaderError(report, "material_builtin_shader", path, "", "Material references a legacy Built-in RP shader.");
            }
            else if (HasExtension(path, ".shader") || HasExtension(path, ".shadergraph"))
            {
                if (HasExtension(path, ".shader") && ContainsPlaceholderMarker(path))
                {
                    placeholderPaths.Add(path);
                    AddShaderError(report, "shader_placeholder_source", path, "", "Shader source contains an unfinished export marker.");
                }
                Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                if (shader == null)
                    AddShaderError(report, "shader_not_imported", path, "", "Unity could not import the shader.");
                else
                    shaders.Add(shader);
            }
        }
        foreach (Material material in materials.OrderBy(AssetDatabase.GetAssetPath, StringComparer.Ordinal).ThenBy(m => m.name))
        {
            string path = AssetDatabase.GetAssetPath(material);
            Shader shader = material.shader;
            if (shader == null)
            {
                AddShaderError(report, "material_shader_missing", path, material.name, "The material has no shader.");
                continue;
            }

            shaders.Add(shader);
            if (IsFallbackShader(shader.name) && !placeholderPaths.Contains(AssetDatabase.GetAssetPath(shader)))
                AddShaderError(report, "material_fallback_shader", path, material.name,
                    $"The material is assigned to a fallback, error, or placeholder shader '{shader.name}'.");
        }

        report.shaders = shaders.Count;
        foreach (Shader shader in shaders.OrderBy(shader => shader.name, StringComparer.Ordinal))
        {
            foreach (var message in ShaderUtil.GetShaderMessages(shader))
            {
                if (message.severity == ShaderCompilerMessageSeverity.Error)
                    AddShaderError(report, "shader_compile_error", AssetDatabase.GetAssetPath(shader), shader.name,
                        $"[{message.platform}] Line {message.line}: {message.message}");
            }
        }
    }

    private static void AddShaderError(HealthReport report, string code, string path, string location, string message)
    {
        report.port41ShaderFindings++;
        report.Add("error", code, path, location, message);
    }

    private static bool IsEvolutionAsset(string path)
    {
        return path.StartsWith(EvolutionRoot + "/", StringComparison.Ordinal)
            || path.StartsWith(FinalEvolutionRoot + "/", StringComparison.Ordinal);
    }

    private static bool IsFallbackShader(string name)
    {
        return name.IndexOf("Fallback", StringComparison.OrdinalIgnoreCase) >= 0 ||
            name.IndexOf("ErrorShader", StringComparison.OrdinalIgnoreCase) >= 0 ||
            name.IndexOf("Placeholder", StringComparison.OrdinalIgnoreCase) >= 0 ||
            name.IndexOf("Dummy", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    internal static bool ContainsPlaceholderMarker(string path)
    {
        return File.ReadLines(AbsoluteAssetPath(path)).Any(line =>
            line.IndexOf("DummyShaderTextExporter", StringComparison.Ordinal) >= 0 ||
            line.IndexOf("M10_CODEX_SHADER_TODO", StringComparison.Ordinal) >= 0);
    }

    internal static bool ReferencesOldBuiltInShader(string path)
    {
        return File.ReadLines(AbsoluteAssetPath(path)).Any(line => BuiltInMaterialShader.IsMatch(line));
    }

    private static string AbsoluteAssetPath(string path)
    {
        return Path.Combine(Application.dataPath, path.Substring("Assets/".Length));
    }

    private static void ScanControllers(HashSet<RuntimeAnimatorController> controllers, HealthReport report)
    {
        var visited = new HashSet<RuntimeAnimatorController>();
        var pending = new Queue<RuntimeAnimatorController>(controllers.OrderBy(AssetDatabase.GetAssetPath, StringComparer.Ordinal));
        while (pending.Count > 0)
        {
            RuntimeAnimatorController controller = pending.Dequeue();
            if (controller == null || !visited.Add(controller))
                continue;

            report.animatorControllers++;
            string path = AssetDatabase.GetAssetPath(controller);
            if (controller is AnimatorOverrideController overrideController)
            {
                RuntimeAnimatorController baseController = overrideController.runtimeAnimatorController;
                if (baseController == null)
                    report.Add("error", "animator_override_missing_base", path, controller.name,
                        "The override controller has no base controller.");
                else
                    pending.Enqueue(baseController);
            }
            else if (controller is AnimatorController stateController)
            {
                var visitedMachines = new HashSet<AnimatorStateMachine>();
                if (stateController.layers.Length == 0)
                    report.Add("warning", "animator_no_layers", path, controller.name, "The controller has no layers.");

                foreach (AnimatorControllerLayer layer in stateController.layers)
                    ScanStateMachine(layer.stateMachine, path, layer.name, visitedMachines, report);
            }
        }
    }

    private static void ScanStateMachine(AnimatorStateMachine machine, string path, string location,
        HashSet<AnimatorStateMachine> visited, HealthReport report)
    {
        if (machine == null)
        {
            report.Add("error", "animator_missing_state_machine", path, location, "A state machine reference is missing.");
            return;
        }
        if (!visited.Add(machine))
            return;

        ChildAnimatorState[] states = machine.states;
        ChildAnimatorStateMachine[] nested = machine.stateMachines;

        if (states.Length == 0 && nested.Length == 0)
            report.Add("warning", "animator_empty_state_machine", path, location, "The state machine has no states.");
        else if (states.Length > 0 && machine.defaultState == null)
            report.Add("warning", "animator_default_state_missing", path, location, "The state machine has no default state.");

        foreach (ChildAnimatorState child in states)
        {
            if (child.state == null)
                report.Add("error", "animator_missing_state", path, location, "A state slot refers to a missing state.");
            else if (child.state.motion == null)
                report.Add("warning", "animator_state_without_motion", path, $"{location}/{child.state.name}",
                    "No clip or blend tree is assigned. Confirm this is an intentional empty state.");
        }
        foreach (ChildAnimatorStateMachine child in nested)
            ScanStateMachine(child.stateMachine, path, $"{location}/{child.stateMachine?.name ?? "<missing>"}", visited, report);
    }

    private static bool HasExtension(string path, string extension)
    {
        return path.EndsWith(extension, StringComparison.OrdinalIgnoreCase);
    }

    private static string HierarchyPath(Transform node)
    {
        var names = new Stack<string>();
        for (Transform current = node; current != null; current = current.parent)
            names.Push(current.name);
        return string.Join("/", names);
    }
}
