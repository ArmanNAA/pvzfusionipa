using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Port41.M11a;
using PlantType = MixData.PlantType;

public struct MixParentInfo
{
    public PlantType ParentA;
    public PlantType ParentB;
    public PlantType Result;

    public MixParentInfo(PlantType parentA, PlantType parentB, PlantType result)
    {
        ParentA = parentA;
        ParentB = parentB;
        Result = result;
    }
}

[Serializable]
public class PlantDevelopData
{
    public static PlantDevelopData Instance => AdvantureConfig.data?.plantDevelopData;
    public int attackLevel;
    public int healthLevel;

    public List<CustomizedPlant> plants = new List<CustomizedPlant>();
    private Dictionary<PlantType, CustomizedPlant> plantDic = new Dictionary<PlantType, CustomizedPlant>();

    public void CustomizePlant(CustomizedPlant plant)
    {
        if (plant == null) return;
        int idx = plants.FindIndex(p => p != null && p.thePlantType == plant.thePlantType);
        if (idx >= 0) plants[idx] = plant;
        else plants.Add(plant);
        UpdateDic(plant);
        PlantDataManager.ApplyModify(plant);
    }

    public void UpdateDic(CustomizedPlant data) { if (data != null) plantDic[data.thePlantType] = data; }

    public void UpdateDics()
    {
        plantDic ??= new Dictionary<PlantType, CustomizedPlant>();
        plantDic.Clear();
        plants ??= new List<CustomizedPlant>();
        foreach (var p in plants) if (p != null) plantDic[p.thePlantType] = p;
    }
}

public class PlantDataManager
{
    public static PlantData.PlantData_ GetPlantData(int plantType) => GetPlantData((PlantType)plantType);

    public static PlantDataAsset GetPlantAsset(int plantType)
    {
        return TypeConfiguration.TryGetPlantAsset(plantType, out var a) ? a : null;
    }

    private static readonly Dictionary<PlantType, PlantData.PlantData_> PlantData_Default = new Dictionary<PlantType, PlantData.PlantData_>();
    private static readonly Dictionary<PlantType, PlantData.PlantData_> PlantData_Modified = new Dictionary<PlantType, PlantData.PlantData_>();
    private static readonly Dictionary<PlantType, bool> unlocked = new Dictionary<PlantType, bool>();
    // Index is the seed packet ID. Values are the classic Adventure clear required by that packet.
    private static readonly int[] classicUnlockStages =
    {
        0, 0, 1, 2, 4, 5, 9, 10, 11, 13, 14, 15, 18, 19, 20, 21, 22,
        23, 24, 27, 28, 29, 31, 32, 33, 34, 36, 37, 38, 39, 40, 41, 42
    };
    private static bool _initialized;

    public static void Init()
    {
        if (_initialized) return;
        _initialized = true;
        PlantData.InitPlantData();
        PlantData_Default.Clear();
        PlantData_Modified.Clear();
        for (int i = 0; i < PlantData.plantData.Length; i++)
        {
            var pd = PlantData.plantData[i];
            if (pd.plantHealth > 0f || pd.cardPrice > 0f || pd.attackDamage > 0f)
            {
                var pt = (PlantType)i;
                PlantData_Default[pt] = pd;
            }
        }
        UpdateUnlockStatus();
        ApplyModify();
    }

    // Unlock rules of the PC game (Lawnf.CheckIfPlantUnlock in PvZ Fusion 3.9, read from its compiled
    // code). 0 = unlocked, 1 = locked until the listed level is cleared, 2 = no rule (always available
    // in the seed picker; the Almanac then needs the plant to have been met on the lawn).
    private static readonly HashSet<int> pcAlwaysUnlocked = new HashSet<int> { 0, 1 };
    private static readonly Dictionary<int, int> pcAdventureRule = new Dictionary<int, int>
    {
        { 2, 1 }, { 3, 2 }, { 4, 4 }, { 5, 5 }, { 6, 9 }, { 7, 10 }, { 8, 11 }, { 9, 13 }, { 10, 14 },
        { 11, 15 }, { 12, 18 }, { 13, 19 }, { 14, 20 }, { 15, 21 }, { 16, 22 }, { 17, 23 }, { 18, 24 },
        { 19, 27 }, { 20, 28 }, { 21, 29 }, { 22, 31 }, { 23, 32 }, { 24, 33 }, { 25, 34 }, { 26, 36 },
        { 27, 37 }, { 28, 38 }, { 29, 39 }, { 30, 40 }, { 31, 41 }, { 32, 42 }, { 34, 45 }, { 35, 45 },
        { 222, 45 }, { 223, 45 }, { 229, 45 }, { 235, 45 }, { 236, 45 }, { 237, 45 }, { 238, 45 },
        { 239, 11 }, { 250, 16 }, { 254, 9 }, { 256, 6 }, { 1027, 8 }, { 1060, 25 }, { 1067, 35 },
        { 1070, 17 }, { 1120, 43 },
    };
    private static readonly Dictionary<int, int[]> pcChallengeRule = new Dictionary<int, int[]>
    {
        { 220, new[] { 175 } }, { 227, new[] { 167 } }, { 241, new[] { 116 } }, { 243, new[] { 115 } },
        { 244, new[] { 162 } }, { 245, new[] { 95, 93 } }, { 248, new[] { 65 } }, { 249, new[] { 40 } },
        { 252, new[] { 62 } },
    };

    private static bool Cleared(bool[] levels, int index) => levels != null && index >= 0 && index < levels.Length && levels[index];

    public static int PcUnlockRule(int id)
    {
        if (pcAlwaysUnlocked.Contains(id)) return 0;
        if (pcAdventureRule.TryGetValue(id, out int adv)) return Cleared(GameAPP.advLevelCompleted, adv) ? 0 : 1;
        if (pcChallengeRule.TryGetValue(id, out int[] clg))
        {
            foreach (int level in clg)
                if (Cleared(GameAPP.clgLevelCompleted, level)) return 0;
            return 1;
        }
        if (id == 253) return Cleared(GameAPP.gameLevelCompleted, 1) ? 0 : 1;
        if (id == 242) return Cleared(GameAPP.survivalLevelCompleted, 8) ? 0 : 1;
        return 2;
    }

    private static bool CheckIfPlantUnlock(PlantType thePlantType)
    {
        int id = (int)thePlantType;
        int pcRule = PcUnlockRule(id);
        if (pcRule != 2) return pcRule == 0;
        if (id >= 0 && id < classicUnlockStages.Length)
        {
            int stage = classicUnlockStages[id];
            return stage == 0 || LevelCompletionData.IsCompleted(LevelType.Advanture, stage);
        }
        int snowStage = thePlantType switch
        {
            PlantType.SpruceShooter => 1,
            PlantType.Shulkflower => 2,
            PlantType.IceLotus => 3,
            PlantType.WaterAloes => 4,
            PlantType.Bamboo => 5,
            PlantType.Thorns => 6,
            PlantType.TumbleSnow => 9,
            PlantType.SnowPresent => 1,
            PlantType.SpruceBallista => 7,
            _ => 0
        };
        if (snowStage > 0) return GameLevel.SnowAdvantureLevelData.ArrivedStage > snowStage;
        int classicStage = thePlantType switch
        {
            PlantType.PineFurnace or PlantType.ElectricOnion => 45,
            PlantType.TallNut => 8,
            PlantType.SpikeRock => 25,
            PlantType.GloomShroom => 17,
            PlantType.CattailPlant => 35,
            _ => 0
        };
        if (classicStage > 0) return LevelCompletionData.IsCompleted(LevelType.Advanture, classicStage);
        if (id >= 0 && id < 260) return true;
        if (id >= 0 && GameAPP.unlockMixPlant[id]) return true;
        return Lawnf.IsBasicPlant(thePlantType);
    }

    public static void UpdateUnlockStatus()
    {
        unlocked.Clear();
        foreach (PlantType pt in Enum.GetValues(typeof(PlantType))) unlocked[pt] = CheckIfPlantUnlock(pt);
    }

    public static bool IsUnlocked(int plantId) => IsUnlocked((PlantType)plantId);

    public static bool IsUnlocked(PlantType plantType)
    {
        if (!_initialized) Init();
        if (unlocked.TryGetValue(plantType, out bool u)) return u;
        u = CheckIfPlantUnlock(plantType);
        unlocked[plantType] = u;
        return u;
    }

    public static PlantData.PlantData_ GetPlantData(PlantType plantType)
    {
        return TryGetActiveOverride(plantType, out var modified) ? modified : GetPlantOriginalData(plantType);
    }

    internal static bool TryGetActiveOverride(PlantType plantType, out PlantData.PlantData_ stats)
    {
        if (!_initialized) Init();
        stats = default;
        if (Board.Instance == null) return false;
        if (GameAPP.theBoardType == (int)LevelType.CustomLevel
            && GameLevel.LevelManager.TryGetLevelData(out var level) && level is GameLevel.CustomLevelData custom
            && custom.SerializedLevelData != null && custom.SerializedLevelData.TryGetPlantStats((int)plantType, out var entry))
        {
            stats = entry.ApplyTo(GetPlantOriginalData(plantType));
            return true;
        }
        return GameAPP.theBoardType == (int)LevelType.StarAdvanture && PlantData_Modified.TryGetValue(plantType, out stats);
    }

    public static PlantData.PlantData_ GetPlantOriginalData(PlantType plantType)
    {
        if (!_initialized) Init();
        if (PlantData_Default.TryGetValue(plantType, out var orig)) return orig;
        int idx = (int)plantType;
        return (idx >= 0 && idx < PlantData.plantData.Length) ? PlantData.plantData[idx] : default;
    }

    internal static void ReloadProfile()
    {
        if (!_initialized)
        {
            if (PlantDevelopData.Instance?.plants.Count > 0) Init();
            return;
        }
        PlantData_Modified.Clear();
        UpdateUnlockStatus();
        ApplyModify();
    }

    public static void ApplyModify()
    {
        if (PlantDevelopData.Instance == null || PlantDevelopData.Instance.plants == null) return;
        foreach (var cp in PlantDevelopData.Instance.plants) if (cp != null) ApplyModify(cp);
        PlantDevelopData.Instance.UpdateDics();
    }

    public static void ApplyModify(CustomizedPlant plant)
    {
        if (plant == null) return;
        if (!_initialized) Init();
        var d = GetPlantOriginalData(plant.thePlantType);
        if (plant.attackInterval > 0f) d.attackInterval = plant.attackInterval;
        if (plant.attackDamage > 0) d.attackDamage = plant.attackDamage;
        if (plant.theHealth > 0) d.plantHealth = plant.theHealth;
        if (plant.cost > 0) d.cardPrice = plant.cost;
        if (plant.cd > 0f) d.coolDownTime = plant.cd;
        PlantData_Modified[plant.thePlantType] = d;
    }

    public static void SyncManifestDefaults()
    {
        if (!_initialized)
        {
            Init();
            return;
        }
        for (int i = 0; i < PlantData.plantData.Length; i++)
        {
            var pd = PlantData.plantData[i];
            if (pd.plantHealth > 0f || pd.cardPrice > 0f || pd.attackDamage > 0f)
            {
                var pt = (PlantType)i;
                PlantData_Default[pt] = pd;
            }
        }
        UpdateUnlockStatus();
        ApplyModify();
    }
}

public class ItemManager : MonoBehaviour
{
    public static ItemManager Instance;
    public Dictionary<BucketType, GameObject> bucketPrefabs = new Dictionary<BucketType, GameObject>();
    private void Awake() { Instance = this; }
    public Bucket SetBucket(Board board, BucketType theBucketType, Vector2 position)
    {
        GameObject prefab = Resources.Load<GameObject>($"Items/Bucket_{theBucketType}") ?? Resources.Load<GameObject>("items/Bucket");
        if (prefab == null) return null;
        var go = Instantiate(prefab, position, Quaternion.identity, board != null ? board.transform : null);
        return go != null ? go.GetComponent<Bucket>() : null;
    }
}

public class PlantMixTreeManager : MonoBehaviour
{
    public static bool CanMixInto(int plantA, int plantB, out int result)
    {
        result = (plantA >= 0 && plantB >= 0) ? MixData.data[plantA, plantB] : 0;
        return result > 0;
    }
    public static bool CanMixInto(int target) => target >= 0;

    public static List<MixData.PlantType> GetAllMixablePlants(MixData.PlantType plantType)
    {
        var result = new List<MixData.PlantType>();
        int idx = (int)plantType;
        if (idx < 0) return result;
        var seen = new HashSet<int>();
        foreach (MixData.PlantType other in Enum.GetValues(typeof(MixData.PlantType)))
        {
            int b = (int)other;
            if (b < 0) continue;
            int target = MixData.data[idx, b];
            if (target > 0 && seen.Add(target))
                result.Add((MixData.PlantType)target);
        }
        return result;
    }

    private static readonly Dictionary<PlantType, PlantMixTreeNode> PlantMixTrees = new Dictionary<PlantType, PlantMixTreeNode>();
    private static readonly Dictionary<PlantType, List<MixParentInfo>> ChildToParents = new Dictionary<PlantType, List<MixParentInfo>>();
    private static bool IsInitialized;

    public static void InitTree()
    {
        if (IsInitialized) return;
        IsInitialized = true;
        MixData.InitMixData();
        BuildMixRelations();
        BuildAllTrees();
        CalculateStatistics();
    }

    public static void Init()
    {
        if (IsInitialized) return;
        IsInitialized = true;
        Debug.Log("[PlantMixTreeManager] Initializing mix trees...");
        MixData.InitMixData();
        BuildMixRelations();
        BuildAllTrees();
        CalculateStatistics();
        Debug.Log($"[PlantMixTreeManager] Ready with {PlantMixTrees.Count} nodes.");
    }

    private static void EnsureNodeExists(PlantType plantType)
    {
        if (!PlantMixTrees.ContainsKey(plantType))
        {
            var node = new PlantMixTreeNode(plantType);
            node.IsBasicPlant = Lawnf.IsBasicPlant(plantType);
            PlantMixTrees[plantType] = node;
        }
    }

    private static void BuildMixRelations()
    {
        PlantMixTrees.Clear();
        ChildToParents.Clear();
        foreach (var kv in MixData.data.AllRecipes())
        {
            var a = (PlantType)kv.Key.Item1;
            var b = (PlantType)kv.Key.Item2;
            var res = (PlantType)kv.Value;
            if ((int)res <= 0) continue;
            EnsureNodeExists(a);
            EnsureNodeExists(b);
            EnsureNodeExists(res);
            var nodeA = PlantMixTrees[a];
            var nodeRes = PlantMixTrees[res];
            nodeA.Recipes[b] = res;
            if (!nodeA.DirectChildren.Contains(nodeRes)) nodeA.DirectChildren.Add(nodeRes);
            if (!ChildToParents.TryGetValue(res, out var list))
            {
                list = new List<MixParentInfo>();
                ChildToParents[res] = list;
            }
            list.Add(new MixParentInfo(a, b, res));
        }
    }

    private static void BuildTreeIterative(PlantMixTreeNode rootNode)
    {
        if (rootNode == null) return;
        rootNode.AllDescendants.Clear();
        var visited = new HashSet<PlantType> { rootNode.PlantType };
        var q = new Queue<(PlantMixTreeNode node, int depth)>();
        q.Enqueue((rootNode, 0));
        while (q.Count > 0)
        {
            var (cur, depth) = q.Dequeue();
            if (cur.DirectChildren == null) continue;
            foreach (var child in cur.DirectChildren)
            {
                if (child == null || !visited.Add(child.PlantType)) continue;
                child.Depth = Mathf.Max(child.Depth, depth + 1);
                rootNode.AllDescendants.Add(child);
                q.Enqueue((child, depth + 1));
            }
        }
    }

    private static void BuildAllTrees() { foreach (var node in PlantMixTrees.Values) BuildTreeIterative(node); }

    private static void CalculateStatistics()
    {
        int basicCount = 0;
        foreach (var node in PlantMixTrees.Values) if (node.IsBasicPlant) basicCount++;
        Debug.Log($"[PlantMixTreeManager] Built {PlantMixTrees.Count} nodes ({basicCount} basic).");
    }

    public static PlantMixTreeNode GetTree(PlantType plantType)
    {
        if (!IsInitialized) Init();
        return PlantMixTrees.TryGetValue(plantType, out var node) ? node : null;
    }

    public static List<MixParentInfo> GetParents(PlantType plantType)
    {
        if (!IsInitialized) Init();
        return ChildToParents.TryGetValue(plantType, out var list) ? new List<MixParentInfo>(list) : new List<MixParentInfo>();
    }

    public static Dictionary<PlantType, PlantType> GetRecipes(PlantType plantType)
    {
        var tree = GetTree(plantType);
        return tree != null && tree.Recipes != null ? new Dictionary<PlantType, PlantType>(tree.Recipes) : new Dictionary<PlantType, PlantType>();
    }

    public static List<PlantType> GetDirectMixablePlants(PlantType plantType)
    {
        var list = new List<PlantType>();
        var tree = GetTree(plantType);
        if (tree?.DirectChildren != null) foreach (var c in tree.DirectChildren) if (c != null) list.Add(c.PlantType);
        return list;
    }

    public static List<PlantType> GetAllMixablePlantsCombined(PlantType plantType)
    {
        var set = new HashSet<PlantType>();
        var tree = GetTree(plantType);
        if (tree != null)
        {
            if (tree.DirectChildren != null) foreach (var c in tree.DirectChildren) if (c != null) set.Add(c.PlantType);
            if (tree.AllDescendants != null) foreach (var d in tree.AllDescendants) if (d != null) set.Add(d.PlantType);
        }
        return new List<PlantType>(set);
    }

    public static List<PlantType> GetAllMixablePlantsCombined(List<PlantType> plants)
    {
        var set = new HashSet<PlantType>();
        if (plants != null) foreach (var p in plants) foreach (var res in GetAllMixablePlantsCombined(p)) set.Add(res);
        return new List<PlantType>(set);
    }

    public static List<List<PlantType>> GetMixPaths(PlantType fromPlant, PlantType toPlant)
    {
        var paths = new List<List<PlantType>>();
        if (GetTree(fromPlant) == null) return paths;
        var visited = new HashSet<PlantType> { fromPlant };
        var queue = new Queue<List<PlantType>>();
        queue.Enqueue(new List<PlantType> { fromPlant });
        while (queue.Count > 0 && paths.Count < 16)
        {
            var cur = queue.Dequeue();
            var last = cur[cur.Count - 1];
            if (last == toPlant) { paths.Add(cur); continue; }
            var node = GetTree(last);
            if (node?.DirectChildren == null || cur.Count >= 6) continue;
            foreach (var next in node.DirectChildren)
            {
                if (next == null || !visited.Add(next.PlantType)) continue;
                queue.Enqueue(new List<PlantType>(cur) { next.PlantType });
            }
        }
        return paths;
    }

    private static void ExportNodethist(PlantMixTreeNode rootNode, StringBuilder dot)
    {
        if (rootNode == null || dot == null) return;
        var visited = new HashSet<PlantType>();
        var q = new Queue<PlantMixTreeNode>();
        q.Enqueue(rootNode);
        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            if (cur == null || !visited.Add(cur.PlantType)) continue;
            if (cur.DirectChildren != null)
            {
                foreach (var c in cur.DirectChildren)
                {
                    if (c == null) continue;
                    dot.AppendLine($"  \"{cur.PlantType}\" -> \"{c.PlantType}\";");
                    q.Enqueue(c);
                }
            }
        }
    }

    public static string ExportthistFormat(PlantType rootPlant)
    {
        var tree = GetTree(rootPlant);
        var sb = new StringBuilder();
        sb.AppendLine("digraph MixTree {");
        if (tree != null) { sb.AppendLine($"  label=\"{rootPlant}\";"); ExportNodethist(tree, sb); }
        sb.AppendLine("}");
        return sb.ToString();
    }

    public static void PrintTree(PlantType plantType)
    {
        var tree = GetTree(plantType);
        if (tree == null)
        {
            Debug.LogWarning($"[PlantMixTreeManager] No tree for {plantType}");
            return;
        }
        Debug.Log($"[PlantMixTreeManager] Tree for {plantType}: Direct={tree.GetDirectChildrenCount()}, All={tree.GetAllDescendantsCount()}");
        tree.PrintTree();
        foreach (var p in GetParents(plantType))
            Debug.Log($"  Parent Recipe: {p.ParentA} + {p.ParentB} -> {p.Result}");
    }

    public static void PrintAllStatistics()
    {
        if (!IsInitialized) Init();
        int totalRecipes = 0;
        int maxDescendants = 0;
        PlantType topPlant = default;
        foreach (var kv in PlantMixTrees)
        {
            totalRecipes += kv.Value.Recipes != null ? kv.Value.Recipes.Count : 0;
            int cnt = kv.Value.GetAllDescendantsCount();
            if (cnt > maxDescendants) { maxDescendants = cnt; topPlant = kv.Key; }
        }
        Debug.Log($"[PlantMixTreeManager] Trees={PlantMixTrees.Count}, Recipes={totalRecipes}, Children={ChildToParents.Count}, Top={topPlant} ({maxDescendants})");
    }

    public static bool TryGetMixResult(PlantType plantA, PlantType plantB, out PlantType result)
    {
        int r = MixData.data[(int)plantA, (int)plantB];
        result = (PlantType)r;
        return r > 0;
    }
}

public static class UIResourcesLoader
{
    private static readonly Stack<GameObject> _uiStack = new Stack<GameObject>();

    public static void Push(string path, Action<UnityEngine.Object> onLoaded = null)
    {
        if (string.IsNullOrEmpty(path)) return;
        var obj = Resources.Load(path);
        if (obj != null) onLoaded?.Invoke(obj);
    }

    public static T Push<T>(UIType type, out T menu) where T : Component
    {
        menu = null;
        string name = type.ToString();
        GameObject prefab = Resources.Load<GameObject>($"UI/prefabs/{name}")
            ?? Resources.Load<GameObject>($"UI/{name}")
            ?? Resources.Load<GameObject>($"UI/InGameMenu/{name}");
        if (prefab != null)
        {
            Transform parent = GameAPP.canvas != null ? GameAPP.canvas.transform : (GameAPP.canvasUp != null ? GameAPP.canvasUp.transform : null);
            GameObject go = parent != null ? UnityEngine.Object.Instantiate(prefab, parent, false) : UnityEngine.Object.Instantiate(prefab);
            if (go != null)
            {
                go.name = prefab.name;
                go.transform.SetAsLastSibling();
                UISafeAreaAdapter.Attach(go);
                UIModalInput.Attach(go);
                if (go.TryGetComponent<BaseMenu>(out var baseMenu))
                {
                    Round17MenuBindings.BindLegacy(baseMenu, prefab.name);
                }
                _uiStack.Push(go);
                menu = go.GetComponent<T>();
                if (menu == null)
                {
                    menu = go.AddComponent<T>();
                }
                return menu;
            }
        }
        return null;
    }

    public static void Pop()
    {
        while (_uiStack.Count > 0)
        {
            var top = _uiStack.Pop();
            if (top != null)
            {
                UnityEngine.Object.Destroy(top);
                return;
            }
        }
    }

    public static void PopAll()
    {
        while (_uiStack.Count > 0)
        {
            var top = _uiStack.Pop();
            if (top != null) UnityEngine.Object.Destroy(top);
        }
    }

    private static readonly Dictionary<UIType, MonoBehaviour> _openMenus = new Dictionary<UIType, MonoBehaviour>();
    private static readonly Stack<UIType> _menuStack = new Stack<UIType>();

    public static void PopTo(UIType uIType)
    {
        while (_menuStack.Count > 0 && _menuStack.Peek() != uIType)
        {
            var top = _menuStack.Pop();
            if (_openMenus.TryGetValue(top, out var mb) && mb != null) mb.gameObject.SetActive(false);
        }
    }

    public static void SetThisMenuDisable()
    {
        if (_menuStack.Count > 0)
        {
            var top = _menuStack.Pop();
            if (_openMenus.TryGetValue(top, out var mb) && mb != null) mb.gameObject.SetActive(false);
        }
    }
}
