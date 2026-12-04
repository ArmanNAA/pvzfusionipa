using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;

public static class Port41M10StageVerifier
{
    [Serializable]
    private sealed class M10StageReport
    {
        public bool passed;
        public int audioClipsLoaded;
        public int customShadersChecked;
        public int shaderCompileErrors;
        public int particlePrefabsChecked;
        public int gridItemPrefabsChecked;
        public int mowerPrefabsChecked;
        public int boardPrefabsChecked;
        public int missingScriptCount;
        public List<string> failures = new List<string>();
    }

    public static void Verify()
    {
        var report = new M10StageReport();
        int exitCode = 0;

        try
        {
            // 1. Verify all audio clips in Assets/Resources/audio
            string[] audioGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/audio" });
            foreach (string g in audioGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null)
                    report.failures.Add($"Failed to load AudioClip: {path}");
                else
                    report.audioClipsLoaded++;
            }

            // 2. Verify all custom shaders in Assets/Resources/shaders + GardenTerrain + scratchcard
            var shaderPaths = AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Resources/shaders" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Concat(new[]
                {
                    "Assets/Shader/GardenTerrain_Animated Pool Surface.shader",
                    "Assets/Resources/board/game/scratchoff/scratchcard.shader"
                })
                .Distinct()
                .ToList();

            foreach (string sp in shaderPaths)
            {
                Shader sh = AssetDatabase.LoadAssetAtPath<Shader>(sp);
                if (sh == null)
                {
                    report.failures.Add($"Missing Shader asset: {sp}");
                    continue;
                }
                report.customShadersChecked++;
                foreach (var msg in ShaderUtil.GetShaderMessages(sh))
                {
                    if (msg.severity == ShaderCompilerMessageSeverity.Error)
                    {
                        report.shaderCompileErrors++;
                        report.failures.Add($"Shader error in {sp} line {msg.line}: {msg.message}");
                    }
                }
            }

            // 3. Verify all prefabs in particle, griditem, mower, board have 0 missing scripts
            string[] prefabRoots =
            {
                "Assets/Resources/particle",
                "Assets/Resources/griditem",
                "Assets/Resources/mower",
                "Assets/Resources/board"
            };
            foreach (string root in prefabRoots)
            {
                string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { root });
                foreach (string g in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(g);
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null)
                    {
                        report.failures.Add($"Failed to load Prefab: {path}");
                        continue;
                    }
                    if (root.EndsWith("/particle")) report.particlePrefabsChecked++;
                    else if (root.EndsWith("/griditem")) report.gridItemPrefabsChecked++;
                    else if (root.EndsWith("/mower")) report.mowerPrefabsChecked++;
                    else if (root.EndsWith("/board")) report.boardPrefabsChecked++;

                    foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
                    {
                        int ms = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                        if (ms > 0)
                        {
                            report.missingScriptCount += ms;
                            report.failures.Add($"Missing script ({ms}) on {path} at {t.name}");
                        }
                    }
                }
            }

            if (report.audioClipsLoaded < 75)
                report.failures.Add($"Expected >=75 audio clips under Resources/audio, got {report.audioClipsLoaded}");
            if (report.customShadersChecked < 27)
                report.failures.Add($"Expected >=27 custom shaders, got {report.customShadersChecked}");
            if (report.gridItemPrefabsChecked < 26)
                report.failures.Add($"Expected >=26 griditem prefabs, got {report.gridItemPrefabsChecked}");

            // 4. Verify staged TMP Dynamic font + materials + shader completeness
            var dynFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/fonts/Dynamic.asset");
            if (dynFont == null || dynFont.atlasTexture == null || dynFont.sourceFontFile == null)
                report.failures.Add("Assets/Resources/fonts/Dynamic.asset failed TMP_FontAsset import or lacks atlas/sourceFontFile.");
            foreach (string fontMat in new[] { "Assets/Resources/fonts/Dynamic_underLay.mat", "Assets/Resources/fonts/fzcq Atlas Material.mat" })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(fontMat);
                if (m == null || m.shader == null || m.mainTexture == null)
                    report.failures.Add($"Font material missing shader or atlas texture: {fontMat}");
            }
            foreach (string sp in shaderPaths)
            {
                if (File.ReadAllText(sp).Contains("M10_CODEX_SHADER_TODO"))
                    report.failures.Add($"Unfinished shader TODO marker in {sp}");
            }

            report.passed = report.failures.Count == 0;
            if (!report.passed)
                exitCode = 1;
        }
        catch (Exception ex)
        {
            report.passed = false;
            report.failures.Add(ex.ToString());
            exitCode = 1;
        }

        string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "logs", "m10a_stage_verification.json"));
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        File.WriteAllText(outPath, JsonUtility.ToJson(report, true) + Environment.NewLine);
        Debug.Log($"[Port41M10StageVerifier] passed={report.passed} audio={report.audioClipsLoaded} shaders={report.customShadersChecked} shaderErrors={report.shaderCompileErrors} particles={report.particlePrefabsChecked} griditems={report.gridItemPrefabsChecked} mowers={report.mowerPrefabsChecked} boards={report.boardPrefabsChecked} missingScripts={report.missingScriptCount}");

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
        else if (exitCode != 0)
            throw new InvalidOperationException("M10a stage verification failed.");
    }
}
