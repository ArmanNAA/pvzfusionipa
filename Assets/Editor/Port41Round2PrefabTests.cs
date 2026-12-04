using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class Port41Round2PrefabTests : AssetModificationProcessor
{
    private static bool protectFontCaches;

    // Rendering a prefab for validation can dirty the source font's dynamic glyph atlas.
    public static void ProtectFontCachesDuringBatchValidation()
    {
        protectFontCaches = Application.isBatchMode;
        if (!protectFontCaches) return;

        // TMP names expanded editor atlases using its lazily initialized primary texture.
        var defaultFont = TMP_Settings.defaultFontAsset;
        if (defaultFont != null)
        {
            _ = defaultFont.atlasTexture;
            InitializeFallbackAtlases(defaultFont.fallbackFontAssetTable);
        }
        InitializeFallbackAtlases(TMP_Settings.fallbackFontAssets);
    }

    private static void InitializeFallbackAtlases(List<TMP_FontAsset> fonts)
    {
        if (fonts == null) return;
        foreach (var font in fonts)
        {
            if (font != null && font.isMultiAtlasTexturesEnabled)
                _ = font.atlasTexture;
        }
    }

    private static string[] OnWillSaveAssets(string[] paths)
    {
        if (!protectFontCaches) return paths;
        return paths.Where(path => AssetDatabase.GetMainAssetTypeAtPath(path) != typeof(TMP_FontAsset)).ToArray();
    }

    public static void ValidateInstantiation()
    {
        // Includes all cleaned prefabs, plus the ordinary menu, almanac, card selector and board entry assets.
        const string cherryCard = "Assets/Resources/plants/cherrybomb/CherryBombCard.prefab";
        var paths = new HashSet<string>(AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/ui/debug" })
            .Select(AssetDatabase.GUIDToAssetPath), StringComparer.Ordinal)
        {
            cherryCard,
            "Assets/Resources/zombies/zombie_football/Zombie_football.fla._Stage_.prefab",
            "Assets/Resources/ui/mainmenu/MainMenuFHD.prefab",
            "Assets/Resources/ui/almanac/Almanac.prefab",
            "Assets/Resources/ui/almanac/AlmanacPlant.prefab",
            "Assets/Resources/ui/ingamemenu/InGameUIFHD.prefab",
            "Assets/Resources/background/background1.prefab"
        };

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            foreach (string path in paths.OrderBy(value => value, StringComparer.Ordinal))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                    throw new InvalidOperationException("Prefab failed to load: " + path);
                var instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                if (instance == null)
                    throw new InvalidOperationException("Prefab failed to instantiate: " + path);
                foreach (Transform node in instance.GetComponentsInChildren<Transform>(true))
                {
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) != 0)
                        throw new InvalidOperationException($"Missing component on {path} / {node.name}");
                }
                if (path == cherryCard)
                {
                    Transform label = instance.transform.Find("Cost");
                    if (!label || !label.TryGetComponent<TextMeshPro>(out var cost) || cost.text != "150")
                        throw new InvalidOperationException("CherryBombCard cost text failed to restore.");
                    var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                        "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                    if (!font || cost.font != font || !font.material || cost.fontSharedMaterial != font.material ||
                        cost.GetComponent<MeshRenderer>().sharedMaterial != font.material)
                        throw new InvalidOperationException("CherryBombCard cost font or shared renderer material is invalid.");
                }
                Object.DestroyImmediate(instance);
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        Debug.Log($"[E6 PREFABS PASS] Loaded and instantiated {paths.Count} prefabs in a preview scene.");
    }
}
