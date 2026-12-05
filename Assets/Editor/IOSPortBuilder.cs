using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class IOSPortBuilder
{
    public static void PerformIOSBuild()
    {
        try
        {
            SetupDynamicChineseFontFallback();
            SetupDynamicEnglishFontFallback();
            SetupAppIcon();
            ConfigureIOSPlayerSettings();
            AssetDatabase.SaveAssets();

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);

            string outPath = GetSetting("PORT41_IOS_EXPORT_PATH", "-port41ExportPath");
            if (string.IsNullOrWhiteSpace(outPath))
            {
                // game-ci/unity-builder only forwards its own env vars into Docker (e.g. BUILD_PATH=build/iOS).
                string ciBuildPath = Environment.GetEnvironmentVariable("BUILD_PATH");
                if (!string.IsNullOrWhiteSpace(ciBuildPath))
                {
                    outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ciBuildPath));
                }
            }
            if (string.IsNullOrWhiteSpace(outPath))
            {
                outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "XcodeExport_Evolution"));
            }
            Debug.Log($"[IOSPortBuilder] Exporting Xcode project to: {outPath}");
            BuildOptions buildOptions = Environment.GetEnvironmentVariable("PORT41_CLEAN_IOS_EXPORT") == "1"
                ? BuildOptions.CleanBuildCache | BuildOptions.DetailedBuildReport
                : BuildOptions.None;
            BuildReport report = BuildPipeline.BuildPlayer(
                new[] { "Assets/Scenes/level0.unity", "Assets/Scenes/level1.unity" },
                outPath,
                BuildTarget.iOS,
                buildOptions
            );

            if (report.summary.result == BuildResult.Succeeded)
            {
                SetProMotion(Path.Combine(outPath, "Info.plist"));
                LinkVision(outPath);
            }
            Debug.Log($"[IOSPortBuilder] Build result: {report.summary.result}, errors: {report.summary.totalErrors}");
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[IOSPortBuilder] Fatal exception: {ex}");
            EditorApplication.Exit(1);
        }
    }

    private static string GetSetting(string envName, string argName)
    {
        string value = Environment.GetEnvironmentVariable(envName);
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value;
        }
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], argName, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }
        return null;
    }

    internal const string ProMotionPlistKey = "CADisableMinimumFrameDurationOnPhone";

    internal static void SetProMotion(string plistPath)
    {
        var document = new PlistDocument();
        document.ReadFromFile(plistPath);
        document.root.SetBoolean(ProMotionPlistKey, true);
        document.root.SetBoolean("UIRequiresFullScreen", true);
        document.root.SetBoolean("UIFileSharingEnabled", true);
        document.root.SetBoolean("LSSupportsOpeningDocumentsInPlace", true);
        document.WriteToFile(plistPath);
    }

    private static void LinkVision(string exportPath)
    {
        string path = PBXProject.GetPBXProjectPath(exportPath);
        var project = new PBXProject();
        project.ReadFromFile(path);
        string fwGuid = project.GetUnityFrameworkTargetGuid();
        string mainGuid = project.GetUnityMainTargetGuid();
        project.AddFrameworkToProject(fwGuid, "Vision.framework", false);
        project.AddFrameworkToProject(mainGuid, "Vision.framework", false);
        project.AddFrameworkToProject(fwGuid, "CoreML.framework", false);
        project.AddFrameworkToProject(mainGuid, "CoreML.framework", false);
        project.WriteToFile(path);
    }

    private static void SetupDynamicChineseFontFallback()
    {
        Font fzcq = AssetDatabase.LoadAssetAtPath<Font>("Assets/Font/fzcq.ttf");
        if (fzcq == null)
        {
            Debug.LogWarning("[IOSPortBuilder] Assets/Font/fzcq.ttf not found; skipping dynamic fallback setup.");
            return;
        }

        const string dynPath = "Assets/Font/fzcq_DynamicFallback.asset";
        TMP_FontAsset dynFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(dynPath);
        if (dynFont == null)
        {
            dynFont = TMP_FontAsset.CreateFontAsset(
                fzcq,
                48,
                5,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true
            );
            AssetDatabase.CreateAsset(dynFont, dynPath);
            if (dynFont.atlasTextures != null && dynFont.atlasTextures.Length > 0 && dynFont.atlasTextures[0] != null)
            {
                dynFont.atlasTextures[0].name = "fzcq_DynamicFallback Atlas";
                AssetDatabase.AddObjectToAsset(dynFont.atlasTextures[0], dynFont);
            }
            if (dynFont.material != null)
            {
                dynFont.material.name = "fzcq_DynamicFallback Material";
                AssetDatabase.AddObjectToAsset(dynFont.material, dynFont);
            }
            EditorUtility.SetDirty(dynFont);
        }

        TMP_Settings tmpSettings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
        if (tmpSettings != null)
        {
            SerializedObject so = new SerializedObject(tmpSettings);
            SerializedProperty fallbacksProp = so.FindProperty("m_fallbackFontAssets");
            if (fallbacksProp != null && fallbacksProp.isArray)
            {
                bool alreadyPresent = false;
                for (int i = 0; i < fallbacksProp.arraySize; i++)
                {
                    if (fallbacksProp.GetArrayElementAtIndex(i).objectReferenceValue == dynFont)
                    {
                        alreadyPresent = true;
                        break;
                    }
                }
                if (!alreadyPresent)
                {
                    int idx = fallbacksProp.arraySize;
                    fallbacksProp.InsertArrayElementAtIndex(idx);
                    fallbacksProp.GetArrayElementAtIndex(idx).objectReferenceValue = dynFont;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(tmpSettings);
                }
            }
        }

        string[] staticFontPaths = new[]
        {
            "Assets/Font/fzcq.asset",
            "Assets/Font/fzjz.asset",
            "Assets/Font/hyxit.asset",
            "Assets/Font/ContinuumBold.asset",
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset",
            "Assets/Resources/fonts & materials/LiberationSans SDF.asset",
        };

        foreach (string fontPath in staticFontPaths)
        {
            TMP_FontAsset staticFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (staticFont == null)
            {
                continue;
            }
            if (staticFont.fallbackFontAssetTable == null)
            {
                staticFont.fallbackFontAssetTable = new List<TMP_FontAsset>();
            }
            if (!staticFont.fallbackFontAssetTable.Contains(dynFont))
            {
                staticFont.fallbackFontAssetTable.Add(dynFont);
                EditorUtility.SetDirty(staticFont);
            }
        }
    }

    private static void SetupDynamicEnglishFontFallback()
    {
        Font englishFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Font/English.ttf");
        if (englishFont == null)
        {
            return;
        }

        const string dynPath = "Assets/Font/English_DynamicFallback.asset";
        TMP_FontAsset dynFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(dynPath);
        if (dynFont == null)
        {
            dynFont = TMP_FontAsset.CreateFontAsset(
                englishFont,
                48,
                5,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true
            );
            AssetDatabase.CreateAsset(dynFont, dynPath);
            if (dynFont.atlasTextures != null && dynFont.atlasTextures.Length > 0 && dynFont.atlasTextures[0] != null)
            {
                dynFont.atlasTextures[0].name = "English_DynamicFallback Atlas";
                AssetDatabase.AddObjectToAsset(dynFont.atlasTextures[0], dynFont);
            }
            if (dynFont.material != null)
            {
                dynFont.material.name = "English_DynamicFallback Material";
                AssetDatabase.AddObjectToAsset(dynFont.material, dynFont);
            }
            EditorUtility.SetDirty(dynFont);
        }

        TMP_Settings tmpSettings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
        if (tmpSettings != null)
        {
            SerializedObject so = new SerializedObject(tmpSettings);
            SerializedProperty fallbacksProp = so.FindProperty("m_fallbackFontAssets");
            if (fallbacksProp != null && fallbacksProp.isArray)
            {
                bool alreadyPresent = false;
                for (int i = 0; i < fallbacksProp.arraySize; i++)
                {
                    if (fallbacksProp.GetArrayElementAtIndex(i).objectReferenceValue == dynFont)
                    {
                        alreadyPresent = true;
                        break;
                    }
                }
                if (!alreadyPresent)
                {
                    fallbacksProp.InsertArrayElementAtIndex(0);
                    fallbacksProp.GetArrayElementAtIndex(0).objectReferenceValue = dynFont;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(tmpSettings);
                }
            }
        }
    }

    private static void SetupAppIcon()
    {
        const string iconPath = "Assets/AppIcon1024.png";
        AssetDatabase.ImportAsset(iconPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(iconPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
        if (iconTex != null)
        {
            int[] sizes = PlayerSettings.GetIconSizesForTargetGroup(BuildTargetGroup.iOS);
            Texture2D[] icons = new Texture2D[sizes.Length];
            for (int i = 0; i < sizes.Length; i++)
            {
                icons[i] = iconTex;
            }
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.iOS, icons);
        }
    }

    private static void ConfigureIOSPlayerSettings()
    {
        string bundleId = GetSetting("PORT41_IOS_BUNDLE_ID", "-port41BundleId");
        if (string.IsNullOrWhiteSpace(bundleId))
        {
            bundleId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.iOS);
        }
        if (string.IsNullOrWhiteSpace(bundleId))
        {
            bundleId = "com.example.pvzrh";
        }
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, bundleId);
        string productName = Environment.GetEnvironmentVariable("PORT41_IOS_PRODUCT_NAME");
        PlayerSettings.productName = string.IsNullOrWhiteSpace(productName) ? "PvZ Fusion EN" : productName;
        PlayerSettings.bundleVersion = "4.2.0";
        PlayerSettings.iOS.buildNumber = "1";
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetArchitecture(BuildTargetGroup.iOS, 1);
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
        PlayerSettings.iOS.appleEnableAutomaticSigning = true;
        string teamId = Environment.GetEnvironmentVariable("PORT41_IOS_TEAM_ID");
        if (string.IsNullOrWhiteSpace(teamId))
        {
            teamId = PlayerSettings.iOS.appleDeveloperTeamID;
        }
        if (string.IsNullOrWhiteSpace(teamId))
        {
            teamId = "YOUR_APPLE_TEAM_ID";
        }
        PlayerSettings.iOS.appleDeveloperTeamID = teamId;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.iOS.hideHomeButton = true;
    }
}
