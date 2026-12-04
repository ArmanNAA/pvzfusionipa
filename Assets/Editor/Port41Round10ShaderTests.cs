using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

public static class Port41Round10ShaderTests
{
    private const string ShaderRoot = "Assets/Resources/shaders/";
    private const string PoolSurfaceShader = "Assets/Shader/GardenTerrain_Animated Pool Surface.shader";
    private const string PoolSurfaceVariants = ShaderRoot + "M10PoolSurface.shadervariants";
    private const string Port41B4 = "Assets/Port41Assets_B4/";
    private const string Port41W5 = "Assets/Port41Assets_W5/";
    private const string Port41W6 = "Assets/Port41Assets_W6/";
    private const string Port41W7 = "Assets/Port41Assets_W7/";
    private const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";
    private const string SpriteShader = "Universal Render Pipeline/2D/Sprite-Unlit-Default";

    internal static readonly string[] ShaderPaths =
    {
        ShaderRoot + "hotatmosphere.shader",
        ShaderRoot + "icedoomeffect.shader",
        ShaderRoot + "icefrozeneffect.shader",
        ShaderRoot + "iceroad.shader",
        ShaderRoot + "fog.shader",
        ShaderRoot + "water2.shader",
        PoolSurfaceShader,
        ShaderRoot + "wheat.shader",
        ShaderRoot + "mixtex/mixtex.shader",
        ShaderRoot + "gray.shader",
        ShaderRoot + "fliter/grayfilter.shader",
        ShaderRoot + "fliter/portalfliter.shader",
        ShaderRoot + "glow/glow.shader",
        ShaderRoot + "superlight/superlight.shader",
        ShaderRoot + "shield/shield.shader",
        ShaderRoot + "starocean/starocean.shader",
        ShaderRoot + "colorful.shader",
        ShaderRoot + "fadedeath.shader",
        ShaderRoot + "white.shader",
        ShaderRoot + "yellow.shader",
        ShaderRoot + "new shader graph.shader",
        ShaderRoot + "ui/travelroguecardwipe.shader",
        ShaderRoot + "ui/uigradienthorizontal.shader",
        ShaderRoot + "ui/uihighlightwithmasksupport.shader",
        ShaderRoot + "uiframe/frame_iridescent.shader",
        ShaderRoot + "uiframe/frame_random.shader",
        "Assets/Resources/board/game/scratchoff/scratchcard.shader"
    };

    private static readonly (string Path, string ShaderName)[] UpgradedMaterials =
    {
        (Port41B4 + "Material/Godray.mat", ParticleShader),
        (Port41B4 + "Material/Spark_White.mat", ParticleShader),
        (Port41B4 + "Material/Spark_Yellow.mat", ParticleShader),
        (Port41W7 + "Material/FlareYellow.mat", ParticleShader),
        (Port41W7 + "Material/LightningArcs01.mat", ParticleShader),
        (Port41W6 + "Resources/shaders/sun/SunParticle.mat", ParticleShader),
        (Port41W5 + "Resources/shaders/Gray.mat", "Shader Graphs/Gray"),
        (Port41W5 + "Resources/shaders/LightGray.mat", "Shader Graphs/Gray"),
        (Port41W5 + "Resources/shaders/shield/Shield_0.mat", "Shader Graphs/Shield"),
        (Port41W6 + "Resources/shaders/mt/white.mat", "Shader Graphs/Colorful"),
        (Port41W7 + "Resources/shaders/mt/LightGray.mat", "Shader Graphs/Gray"),
        (Port41W6 + "Resources/plants/gatlingpea/ultimatebiggatling/ultimatebigsniper/UltimateBigSniper_mt_laser.mat",
            SpriteShader)
    };

    public static void Run()
    {
        Port41EngineeringTests.Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS
            && PlayerSettings.GetGraphicsAPIs(BuildTarget.iOS).Contains(GraphicsDeviceType.Metal),
            "E13 shader verification requires the iOS Metal target.");

        var shaders = ShaderPaths.Select(AssetDatabase.LoadAssetAtPath<Shader>).ToArray();
        for (int i = 0; i < shaders.Length; i++)
        {
            string path = ShaderPaths[i];
            Port41EngineeringTests.Require(shaders[i] != null && shaders[i].passCount > 0
                && !Port41AssetHealthChecker.ContainsPlaceholderMarker(path), $"E13 incomplete shader: {path}");
        }

        foreach (var upgrade in UpgradedMaterials)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(upgrade.Path);
            Port41EngineeringTests.Require(material != null && material.shader != null
                && material.shader.name == upgrade.ShaderName
                && !Port41AssetHealthChecker.ReferencesOldBuiltInShader(upgrade.Path),
                $"E13 incorrect shader upgrade: {upgrade.Path}");
            if (upgrade.ShaderName == ParticleShader)
                VerifyParticleBinding(material, upgrade.Path);
        }

        string[] materialPaths = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Resources/shaders" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.Ordinal).ToArray();
        Port41EngineeringTests.Require(materialPaths.Length == 54,
            $"E13 expected 54 staged shader materials, found {materialPaths.Length}.");
        foreach (string path in materialPaths)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Port41EngineeringTests.Require(material != null && material.shader != null
                && !Port41AssetHealthChecker.ReferencesOldBuiltInShader(path),
                $"E13 unusable shader material: {path}");
        }

        Shader poolShader = AssetDatabase.LoadAssetAtPath<Shader>(PoolSurfaceShader);
        var retainedVariants = AssetDatabase.LoadAssetAtPath<ShaderVariantCollection>(PoolSurfaceVariants);
        // Preserve the authored pool shader in the player even when its material is created at runtime.
        var baseVariant = new ShaderVariantCollection.ShaderVariant(poolShader, PassType.Normal);
        Port41EngineeringTests.Require(retainedVariants != null && retainedVariants.Contains(baseVariant),
            "E13 the GardenTerrain pool shader is missing its Resources variant.");

        string[] bundleAssets = ShaderPaths.Concat(materialPaths).Concat(UpgradedMaterials.Select(item => item.Path))
            .Append(PoolSurfaceVariants).Distinct(StringComparer.Ordinal).ToArray();
        string output = Port41VerificationPaths.Artifact("e13_metal_shader_bundle");
        Directory.CreateDirectory(output);
        var bundle = new AssetBundleBuild { assetBundleName = "m10-urp-ios-metal", assetNames = bundleAssets };
        Port41EngineeringTests.Require(
            BuildPipeline.BuildAssetBundles(output, new[] { bundle }, BuildAssetBundleOptions.ForceRebuildAssetBundle, BuildTarget.iOS) != null,
            "E13 the iOS Metal shader and material bundle failed to build.");

        foreach (Shader shader in shaders.Concat(bundleAssets.Where(path => path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
            .Select(path => AssetDatabase.LoadAssetAtPath<Material>(path).shader)).Distinct())
        {
            foreach (var message in ShaderUtil.GetShaderMessages(shader))
                Port41EngineeringTests.Require(message.severity != ShaderCompilerMessageSeverity.Error,
                    $"E13 {shader.name} [{message.platform}] line {message.line}: {message.message}");
        }

        Debug.Log("[E13 METAL PASS] 27 custom shaders and 54 staged plus 12 upgraded materials built for iOS Metal.");
    }

    private static void VerifyParticleBinding(Material material, string path)
    {
        Port41EngineeringTests.Require(material.GetTexture("_BaseMap") != null
            && material.HasProperty("_BaseColor") && Mathf.Approximately(material.GetFloat("_Surface"), 1f)
            && Mathf.Approximately(material.GetFloat("_ZWrite"), 0f)
            && material.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"),
            $"E13 particle texture, color or blend migration was lost: {path}");
    }
}
