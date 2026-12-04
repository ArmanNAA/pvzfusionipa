#if UNITY_IOS
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

internal static class IOSSceneLifecyclePostBuild
{
    private const string ManifestKey = "UIApplicationSceneManifest";
    private const string ConfigurationsKey = "UISceneConfigurations";
    private const string ApplicationRole = "UIWindowSceneSessionRoleApplication";

    [PostProcessBuild(1000)]
    private static void ConfigureSceneManifest(BuildTarget target, string outputPath)
    {
        if (target != BuildTarget.iOS || !Application.unityVersion.StartsWith("2022.3.62f", StringComparison.Ordinal))
        {
            return;
        }

        string plistPath = Path.Combine(outputPath, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(plistPath);

        PlistElementDict manifest = GetOrCreateDictionary(plist.root, ManifestKey);
        PlistElementDict configurations = GetOrCreateDictionary(manifest, ConfigurationsKey);
        PlistElementArray applicationConfigurations;
        if (configurations.values.TryGetValue(ApplicationRole, out PlistElement existingRole))
        {
            applicationConfigurations = existingRole as PlistElementArray
                ?? throw new InvalidDataException($"{ApplicationRole} must be an array in Info.plist.");
            if (applicationConfigurations.values.Count > 0)
            {
                return;
            }
        }
        else
        {
            applicationConfigurations = configurations.CreateArray(ApplicationRole);
        }

        manifest.SetBoolean("UIApplicationSupportsMultipleScenes", false);
        PlistElementDict mainScene = applicationConfigurations.AddDict();
        mainScene.SetString("UISceneConfigurationName", "Unity iOS Scene");
        mainScene.SetString("UISceneClassName", "UIWindowScene");
        mainScene.SetString("UISceneDelegateClassName", "IOSSceneLifecycleDelegate");
        plist.WriteToFile(plistPath);
    }

    private static PlistElementDict GetOrCreateDictionary(PlistElementDict parent, string key)
    {
        if (!parent.values.TryGetValue(key, out PlistElement value))
        {
            return parent.CreateDict(key);
        }

        return value as PlistElementDict
            ?? throw new InvalidDataException($"{key} must be a dictionary in Info.plist.");
    }
}
#endif
