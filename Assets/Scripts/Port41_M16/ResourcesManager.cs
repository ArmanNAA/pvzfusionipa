using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

public class ResourcesManager
{
    public readonly Dictionary<PlantType, GameObject> plantPrefabs = new Dictionary<PlantType, GameObject>();
    public readonly Dictionary<PlantType, List<GameObject>> _plantPrefabs = new Dictionary<PlantType, List<GameObject>>();
    public readonly Dictionary<PlantType, GameObject> plantPreviews = new Dictionary<PlantType, GameObject>();
    public readonly Dictionary<PlantType, List<GameObject>> _plantPreviews = new Dictionary<PlantType, List<GameObject>>();
    public readonly Dictionary<PlantType, int> plantSkinDic = new Dictionary<PlantType, int>();
    public readonly Dictionary<ZombieType, GameObject> zombiePrefabs = new Dictionary<ZombieType, GameObject>();
    public readonly Dictionary<ZombieType, Sprite> zombieSprites = new Dictionary<ZombieType, Sprite>();
    public readonly Dictionary<BulletType, GameObject> bulletPrefabs = new Dictionary<BulletType, GameObject>();
    public readonly Dictionary<ParticleType, GameObject> particlePrefabs = new Dictionary<ParticleType, GameObject>();
    public readonly Dictionary<GridItemType, GameObject> gridItemPrefabs = new Dictionary<GridItemType, GameObject>();
    public readonly Dictionary<EquipmentType, GameObject> equipmentPrefabs = new Dictionary<EquipmentType, GameObject>();
    public readonly Dictionary<SceneType, GameObject> backgroundPrefabs = new Dictionary<SceneType, GameObject>();
    public readonly Dictionary<FunctionCardType, GameObject> specialCards = new Dictionary<FunctionCardType, GameObject>();
    public readonly Dictionary<CardBgType, Sprite> CardBgTypes = new Dictionary<CardBgType, Sprite>();
    public readonly Dictionary<PetType, GameObject> petPrefabs = new Dictionary<PetType, GameObject>();
    public readonly List<PlantType> allPlants = new List<PlantType>();
    public readonly List<ZombieType> allZombieTypes = new List<ZombieType>();
    public readonly List<BulletType> allBullets = new List<BulletType>();
    public readonly List<ParticleType> allParticles = new List<ParticleType>();
    public readonly List<GameObject> gravePrefabs = new List<GameObject>();
    public readonly Dictionary<GardenToolType, AnimTool> ToolAnimPrefabs = new Dictionary<GardenToolType, AnimTool>();
    public readonly Dictionary<Item, Sprite> ZenGardenGoodsSprites = new Dictionary<Item, Sprite>();
    private bool zombieSpritesLoaded;

    public ResourcesManager()
    {
    }

    public void EnsureZombieSpritesLoaded()
    {
        if (zombieSpritesLoaded) return;
        zombieSpritesLoaded = true;
        var loaded = Resources.LoadAll<Sprite>("zombieimage");
        if (loaded == null) return;
        foreach (var sprite in loaded)
        {
            if (sprite != null && Enum.TryParse<ZombieType>(sprite.name, ignoreCase: true, out var zType) && !zombieSprites.ContainsKey(zType))
                zombieSprites[zType] = sprite;
        }
    }

    public Sprite GetZombieSprite(ZombieType type)
    {
        EnsureZombieSpritesLoaded();
        if (zombieSprites.TryGetValue(type, out var direct) && direct != null)
            return direct;
        string name = Enum.GetName(typeof(ZombieType), type);
        if (!string.IsNullOrEmpty(name))
        {
            var single = Resources.Load<Sprite>($"zombieimage/{name}");
            if (single != null)
            {
                zombieSprites[type] = single;
                return single;
            }
        }
        if ((int)type == 233)
        {
            if (zombieSprites.TryGetValue((ZombieType)41, out var ironGarg) && ironGarg != null) return ironGarg;
            if (zombieSprites.TryGetValue(ZombieType.Gargantuar, out var garg) && garg != null) return garg;
        }
        return null;
    }
    public Sprite GetCardBackground(CardBgType type)
    {
        if (CardBgTypes.TryGetValue(type, out var background) && background != null) return background;
        background = Resources.Load<Sprite>($"ui/cards/SeedPacket_{type}");
        if (background != null) CardBgTypes[type] = background;
        return background;
    }

    private static readonly Dictionary<PlantType, string[]> SkinPaths = new Dictionary<PlantType, string[]>
    {
        { PlantType.EndoFlame, new[] { "plants/uniqueplants/endoflame/endoflame1/EndoFlame1", "plants/uniqueplants/endoflame/endoflame2/EndoFlame2" } },
        { PlantType.Squalour, new[] { "plants/squash/squalour/Squalour1", "plants/squash/squalour/squalour2/Squalour2" } },
        { PlantType.BigSunNut, new[] { "plants/travel/supersunnut/BigSunNut1" } },
        { PlantType.HypnoEmperor, new[] { "plants/travel/hyponot/HypnoEmperor1" } },
        { PlantType.UltimateGatling, new[] { "plants/ultimategatling/UltimateGatling1" } },
        { PlantType.UltimateTorch, new[] { "plants/torchwood/ultimatetorch/UltimateTorch1" } },
        { PlantType.UltimateChomper, new[] { "plants/_mixer/superchomper/ultimatechomper/UltimateChomper1" } },
        { PlantType.UltimateFume, new[] { "plants/_mixer/icedoomfume/ultimatefume1/Ultimatefume1" } },
        { PlantType.SuperSunNut, new[] { "plants/travel/supersunnut/SuperSunNut1" } },
        { PlantType.ObsidianSpike, new[] { "plants/travel/obsidianspike/ObsidianSpike1" } },
        { PlantType.DoomGatling, new[] { "plants/travel/doomgatling/DoomGatling1" } },
        { PlantType.UltimateSunflower, new[] { "plants/sunflower/ultimatesunflower/UltimateSunflower1" } },
        { PlantType.JalaSquash, new[] { "plants/squash/JalaSquash1" } },
        { PlantType.SnowGatlingPuff, new[] { "plants/_mixer/doublepuff/snowgatlingpuff/SnowGatlingPuff1" } },
        { PlantType.IceBean, new[] { "plants/icebean/magic landie/IceBean1" } },
        { PlantType.CattailLour, new[] { "plants/cattailplant/cattaillour/CattailLour1" } },
        { PlantType.UltimateStar, new[] { "plants/travel/ultimatestar/ultimatestar1/UltimateStar1" } },
        { PlantType.UltimateGloom, new[] { "plants/travel/ultimategloom/UltimateGloom1" } },
        { PlantType.PinkOnion, new[] { "plants/electriconion/pinkonion/PinkOnion1" } },
        { PlantType.UltimatePumpkin, new[] { "plants/pumpkin/ultimatepumpkin/ultimatepumpkin1/UltimatePumpkin1" } },
        { PlantType.UltimateSpring, new[] { "plants/fumeshroom/ultimatespring/UltimateSpring1" } },
        { PlantType.UltimateTallNut, new[] { "plants/tallnut/ultimatetallnut/UltimateTallNut1" } },
        { PlantType.UltimateMelon, new[] { "plants/melonpult/ultimatemelon/UltimateMelon1" } },
        { PlantType.UltimateLunarCabbage, new[] { "plants/cabbagepult/lunarcabbage/lunarcabbage1/LunarCabbage1" } },
    };

    [Serializable]
    private sealed class EquippedSkins
    {
        public EquippedSkins() { }
        public List<PlantSkinData> plants = new List<PlantSkinData>();
    }

    private EvolutionModeSaves skinProfile;
    private const string SkinFile = "equipped-plant-skins.json";

    private void EnsureSkinProfile()
    {
        var profile = EvolutionModeSaves.Current;
        if (ReferenceEquals(skinProfile, profile)) return;
        skinProfile = profile;
        foreach (var pair in _plantPrefabs) plantPrefabs[pair.Key] = pair.Value[0];
        foreach (var pair in _plantPreviews) plantPreviews[pair.Key] = pair.Value[0];
        plantSkinDic.Clear();
        var save = EvolutionSaveProfiles.Current.LegacySaves().Load<EquippedSkins>(SkinFile);
        SkinListToDic(save.plants);
    }

    internal bool CanEquipSkin(PlantType type) => GameAPP.developerMode
        || !Enum.TryParse(type.ToString(), out SkinLevel challenge)
        || GameAPP.skinLevelCompleted.Contains((int)challenge);

    internal int GetSkinCount(PlantType type)
    {
        if (!SkinPaths.TryGetValue(type, out var paths)) return 1;
        EnsureSkinProfile();
        if (_plantPrefabs.TryGetValue(type, out var cached)) return cached.Count;
        var normal = GameAPP.plantPrefab[(int)type];
        if (normal == null) return 1;
        var prefabs = new List<GameObject> { normal };
        var previews = new List<GameObject> { GameAPP.prePlantPrefab[(int)type] ?? normal };
        foreach (string path in paths)
        {
            var prefab = Resources.Load<GameObject>(path + "Prefab");
            if (prefab == null || !prefab.TryGetComponent<Plant>(out _)) break;
            prefabs.Add(prefab);
            previews.Add(Resources.Load<GameObject>(path + "Preview") ?? prefab);
        }
        _plantPrefabs[type] = prefabs;
        _plantPreviews[type] = previews;
        return prefabs.Count;
    }

    public int GetSkin(PlantType type)
    {
        if (!SkinPaths.ContainsKey(type)) return 0;
        EnsureSkinProfile();
        return plantSkinDic.TryGetValue(type, out int skin) ? skin : 0;
    }

    internal GameObject GetEquippedPrefab(PlantType type, bool preview = false)
    {
        int index = IsChallengePlant(type) ? 1 : GetSkin(type);
        if (index <= 0 || index >= GetSkinCount(type)) return null;
        return (preview ? _plantPreviews : _plantPrefabs)[type][index];
    }

    private void LoadBullet()
    {
        foreach (BulletType bt in Enum.GetValues(typeof(BulletType)))
        {
            int id = (int)bt;
            var go = GameAPP.bulletPrefab[id] ?? Resources.Load<GameObject>($"Bullet/Prefabs/{bt}");
            if (go != null)
            {
                bulletPrefabs[bt] = go;
                if (!allBullets.Contains(bt)) allBullets.Add(bt);
            }
        }
    }
    private void LoadCursePlant()
    {
        LoadNormalSkin();
    }
    private void LoadGraves()
    {
        for (int i = 0; i < 6; i++)
        {
            var g = Resources.Load<GameObject>($"GridItem/Grave/Graves_{i}");
            if (g != null && !gravePrefabs.Contains(g)) gravePrefabs.Add(g);
        }
    }
    private void LoadGridItem()
    {
        LoadGraves();
        LoadGridItem(GridItemType.CraterDay, "GridItem/Crater/CraterDay");
        LoadGridItem(GridItemType.IceBlock, "GridItem/FreezedPlant/IceBlock");
        LoadGridItem(GridItemType.Ladder, "GridItem/Ladder");
        LoadGridItem(GridItemType.ScaryPot, "GridItem/ScaryPot/ScaryPot");
        LoadGridItem(GridItemType.ScaryPot_plant, "GridItem/ScaryPot/ScaryPot_plant");
        LoadGridItem(GridItemType.ScaryPot_zombie, "GridItem/ScaryPot/ScaryPot_zombie");
        LoadGridItem(GridItemType.ScaryPot_gold, "GridItem/ScaryPot/ScaryPot_gold");
    }
    private void LoadGridItem(GridItemType theItemType, string path)
    {
        var go = GameAPP.gridItemPrefab[(int)theItemType] ?? Resources.Load<GameObject>(path);
        if (go != null) gridItemPrefabs[theItemType] = go;
    }
    private void LoadNormalSkin()
    {
        foreach (PlantType pt in Enum.GetValues(typeof(PlantType)))
        {
            int id = (int)pt;
            if (id < 0) continue;
            var pf = GameAPP.plantPrefab[id];
            if (pf != null) plantPrefabs[pt] = pf;
            var pv = GameAPP.prePlantPrefab[id] ?? pf;
            if (pv != null) plantPreviews[pt] = pv;
            if (pf != null && !allPlants.Contains(pt)) allPlants.Add(pt);
        }
    }
    private void LoadPlant()
    {
        LoadNormalSkin();
        LoadSkin();
    }
    private void LoadPlant(PlantType thePlantType, string path, string prefabSuffix = "prefab", string previewSuffix = "preview")
    {
        if (string.IsNullOrEmpty(path)) return;
        var pf = Resources.Load<GameObject>(path);
        if (pf != null) plantPrefabs[thePlantType] = pf;
        var pv = Resources.Load<GameObject>(path + "_" + previewSuffix) ?? pf;
        if (pv != null) plantPreviews[thePlantType] = pv;
        if (!allPlants.Contains(thePlantType)) allPlants.Add(thePlantType);
    }
    private void LoadPlantWalker()
    {
        LoadPlant((PlantType)1247, "Plants/NightSnowPlants/SnowBird/SnowBird");
        LoadPlant((PlantType)1248, "Plants/NightSnowPlants/Leigon/Legion");
    }
    private void LoadSkin() => EnsureSkinProfile();

    private static bool IsChallengePlant(PlantType type) => Board.Instance != null
        && GameAPP.theBoardType == (int)LevelType.SkinLevel
        && Enum.TryParse(type.ToString(), out SkinLevel level) && (int)level == GameAPP.theBoardLevel;

    public void SetSkin(PlantType type, int index)
    {
        // The challenge preview is resolved from the active board. Its cleanup can run
        // after the next board has already started.
        if (!IsChallengePlant(type)) ApplySkin(type, index);
    }

    private void ApplySkin(PlantType type, int index)
    {
        int count = GetSkinCount(type);
        if (index < 0 || index >= count || !_plantPrefabs.TryGetValue(type, out var prefabs)) return;
        plantSkinDic[type] = index;
        plantPrefabs[type] = prefabs[index];
        plantPreviews[type] = _plantPreviews[type][index];
    }

    internal bool EquipSkin(PlantType type, int index)
    {
        if (!CanEquipSkin(type) || index < 0 || index >= GetSkinCount(type)) return false;
        var store = EvolutionSaveProfiles.Current.LegacySaves();
        var save = store.Load<EquippedSkins>(SkinFile);
        save.plants ??= new List<PlantSkinData>();
        save.plants.RemoveAll(item => item == null || item.thePlantType == type);
        if (index != 0) save.plants.Add(new PlantSkinData { thePlantType = type, skinIndex = index });
        if (!store.TrySave(SkinFile, save)) return false;
        ApplySkin(type, index);
        return true;
    }

    public List<PlantSkinData> SkinDicToList()
    {
        var list = new List<PlantSkinData>();
        foreach (var kv in plantSkinDic)
            list.Add(new PlantSkinData { thePlantType = kv.Key, skinIndex = kv.Value });
        return list;
    }
    public void SkinListToDic(List<PlantSkinData> list)
    {
        if (list == null) return;
        foreach (var item in list)
            if (item != null && CanEquipSkin(item.thePlantType)) ApplySkin(item.thePlantType, item.skinIndex);
    }
}
