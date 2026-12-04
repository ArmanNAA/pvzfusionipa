using System.Collections;
using System.IO;
using System.Linq;
using GardenTerrain;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using static Port41EngineeringTests;

public static class Port41Round12TerrainTests
{
    private const string ShaderRoot = "Assets/Resources/custommap/shader/";
    private const string PoolShader = "Assets/Shader/GardenTerrain_Animated Pool Surface.shader";
    private const string PoolVariants = "Assets/Resources/shaders/M10PoolSurface.shadervariants";
    private static readonly string[] Shaders =
    {
        ShaderRoot + "conerinner.shader",
        ShaderRoot + "coneroutter.shader",
        ShaderRoot + "coners.shader",
        ShaderRoot + "half_x.shader",
        ShaderRoot + "half_y.shader",
        PoolShader
    };

    public static void Run()
    {
        Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS
            && PlayerSettings.GetGraphicsAPIs(BuildTarget.iOS).Contains(GraphicsDeviceType.Metal),
            "E15 needs active iOS Metal for terrain verification.");

        var shaderAssets = Shaders.Select(AssetDatabase.LoadAssetAtPath<Shader>).ToArray();
        for (int i = 0; i < shaderAssets.Length; i++)
        {
            Shader shader = shaderAssets[i];
            Require(shader != null && shader.passCount > 0 && shader.name != "Hidden/InternalErrorShader",
                $"E15 invalid shader at {Shaders[i]}.");
        }

        var materialPaths = AssetDatabase.FindAssets("t:Material", new[] { ShaderRoot.TrimEnd('/') })
            .Select(AssetDatabase.GUIDToAssetPath).ToArray();
        foreach (string path in materialPaths)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Require(material != null && material.shader != null && shaderAssets.Contains(material.shader),
                $"E15 terrain material is missing its custom shader: {path}.");
            Require(material.GetTexture("_Dirt") != null && material.GetTexture("_Texture2D") != null,
                $"E15 terrain material must bind both provided surface textures: {path}.");
        }

        var bundle = new AssetBundleBuild
        {
            assetBundleName = "m12-terrain-ios-metal",
            assetNames = Shaders.Concat(materialPaths).Append(PoolVariants).ToArray()
        };
        string output = Port41VerificationPaths.Artifact("e15_metal_terrain_bundle");
        Directory.CreateDirectory(output);
        Require(BuildPipeline.BuildAssetBundles(output, new[] { bundle },
            BuildAssetBundleOptions.ForceRebuildAssetBundle, BuildTarget.iOS) != null, "E15 terrain Metal bundle failed.");
        foreach (Shader shader in shaderAssets)
        foreach (var message in ShaderUtil.GetShaderMessages(shader))
            Require(message.severity != ShaderCompilerMessageSeverity.Error,
                $"E15 {shader.name} [{message.platform}]: {message.message}");

        var terrain = LoadComponent<DualGridTerrain>("GridMap");
        Require(terrain.logicMap != null && terrain.renderMap != null && terrain.grass != null
            && terrain.soil != null && terrain.renderTiles != null && terrain.renderTiles.Length == 16,
            "E15 authored binary terrain materials must resolve.");
        foreach (DualGridRenderTile tile in terrain.renderTiles)
            Require(tile != null && tile.GetSprite(Vector3Int.zero) != null, "E15 authored tile must resolve to a sprite.");
        var fullGrass = terrain.renderTiles[15];
        var positions = Enumerable.Range(-5, 11).Select(x => new Vector3Int(x, x * 2, 0)).ToArray();
        Sprite[] samples = positions.Select(fullGrass.GetSprite).ToArray();
        Require(samples.Distinct().Count() > 1 && samples.SequenceEqual(positions.Select(fullGrass.GetSprite)),
            "E15 staged variant sprites must vary by position and remain stable across refreshes.");
        Debug.Log("[E15 TERRAIN METAL PASS] Six shaders and existing terrain materials built for iOS Metal; all authored binary tiles resolve.");
    }

    public static IEnumerator RunLive()
    {
        var binarySource = LoadComponent<DualGridTerrain>("GridMap");
        var multiSource = LoadComponent<DualGridTerrainMulti>("ClassicTowerLawn");
        Require(multiSource.logicMap != null && multiSource.renderMap != null
            && multiSource.materials.Count >= 4 && multiSource.pairs.Count > 0, "E15 authored multi-terrain tables.");
        var root = new GameObject("E15 terrain test");
        root.SetActive(false);
        try
        {
            var binary = CreateGrid<DualGridTerrain>(root.transform, "Binary");
            binary.grass = binarySource.grass;
            binary.soil = binarySource.soil;
            binary.renderTiles = binarySource.renderTiles;

            var multi = CreateGrid<DualGridTerrainMulti>(root.transform, "Multi");
            multi.materials = multiSource.materials;
            multi.pairs = multiSource.pairs;
            multi.waterLogicTile = multiSource.waterLogicTile;
            root.SetActive(true);
            yield return null;

            var boundary = new Vector3Int(20, -13, 0);
            binary.logicMap.SetTile(boundary, binary.grass);
            yield return null;
            yield return null;
            Require(binary.renderMap.GetTile(boundary) == binary.renderTiles[1]
                && binary.renderMap.GetTile(boundary - Vector3Int.right) == binary.renderTiles[2]
                && binary.renderMap.GetTile(boundary - Vector3Int.up) == binary.renderTiles[4]
                && binary.renderMap.GetTile(boundary - Vector3Int.right - Vector3Int.up) == binary.renderTiles[8]
                && binary.renderMap.GetSprite(boundary) != null, "E15 a logical edit refreshes all four corners.");

            binary.logicMap.SetTile(boundary, null);
            yield return null;
            yield return null;
            Require(!binary.renderMap.HasTile(boundary)
                && !binary.renderMap.HasTile(boundary - Vector3Int.right - Vector3Int.up),
                "E15 clearing the source edge must also remove stale render tiles.");

            TerrainPairEntry pair = multi.pairs[0];
            TileBase high = multi.materials[pair.highIndex].logicTile;
            TileBase low = multi.materials[pair.lowIndex].logicTile;
            var cell = new Vector3Int(4, 3, 0);
            multi.SetLogicalTile(cell, high);
            multi.SetLogicalTile(cell + Vector3Int.up, high);
            multi.SetLogicalTile(cell + Vector3Int.right, low);
            multi.SetLogicalTile(cell + Vector3Int.right + Vector3Int.up, low);
            Require(multi.renderMap.GetTile(cell) == pair.tiles[5] && multi.renderMap.GetSprite(cell) != null,
                "E15 mixed terrain uses its authored transition mask and visible sprite.");
            multi.SetLogicalTile(cell + Vector3Int.right, high);
            multi.SetLogicalTile(cell + Vector3Int.right + Vector3Int.up, high);
            Require(multi.renderMap.GetTile(cell) == multi.materials[pair.highIndex].pureTile,
                "E15 single-material neighborhood returns the supplied base tile.");
            multi.logicMap.ClearAllTiles();
            multi.RefreshAll();
            Require(!multi.renderMap.HasTile(cell), "E15 full refresh clears tiles retained from previous bounds.");
            Debug.Log("[E15 TERRAIN LIVE PASS] Tilemap change events refresh four boundary cells, authored material pairs and deterministic visible tiles.");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static T LoadComponent<T>(string name) where T : Component
    {
        var prefab = Resources.Load<GameObject>("background/prefab/" + name);
        var component = prefab != null ? prefab.GetComponentInChildren<T>(true) : null;
        Require(component != null, $"E15 staged terrain prefab {name} must contain {typeof(T).Name}.");
        return component;
    }

    private static T CreateGrid<T>(Transform root, string name) where T : DualGridTilemap
    {
        var grid = new GameObject(name, typeof(Grid));
        grid.transform.SetParent(root, false);
        var terrain = grid.AddComponent<T>();
        terrain.logicMap = CreateMap(grid.transform, "Logic");
        terrain.renderMap = CreateMap(grid.transform, "Render");
        return terrain;
    }

    private static Tilemap CreateMap(Transform parent, string name)
    {
        var map = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        map.transform.SetParent(parent, false);
        return map.GetComponent<Tilemap>();
    }
}
