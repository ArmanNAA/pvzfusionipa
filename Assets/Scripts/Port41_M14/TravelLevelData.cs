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
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class TravelLevelData : SurvivalLevelData
{
    public static readonly Dictionary<int, SceneType> LandScenes = new Dictionary<int, SceneType>
    {
        { 1, (SceneType)6 }, { 2, (SceneType)7 }, { 3, (SceneType)2 }, { 4, (SceneType)3 },
        { 5, (SceneType)10 }, { 6, (SceneType)12 }, { 7, (SceneType)13 }
    };

    public static readonly Dictionary<int, SceneType> WaterScenes = new Dictionary<int, SceneType>
    {
        { 1, (SceneType)2 }, { 2, (SceneType)3 }, { 3, (SceneType)26 }, { 4, (SceneType)32 },
        { 5, (SceneType)23 }, { 6, (SceneType)33 }, { 7, (SceneType)34 }
    };

    public static readonly Dictionary<int, List<ZombieType>> LandSpawns = new Dictionary<int, List<ZombieType>>
    {
        { 1, new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4 } },
        { 2, new List<ZombieType> { (ZombieType)87, (ZombieType)3, (ZombieType)106, (ZombieType)108 } },
        { 3, new List<ZombieType> { (ZombieType)87, (ZombieType)80, (ZombieType)114, (ZombieType)210 } },
        { 4, new List<ZombieType> { (ZombieType)4, (ZombieType)5, (ZombieType)3, (ZombieType)9, (ZombieType)64 } },
        { 5, new List<ZombieType> { (ZombieType)82, (ZombieType)77, (ZombieType)6, (ZombieType)10 } },
        { 6, new List<ZombieType> { (ZombieType)109, (ZombieType)66, (ZombieType)78, (ZombieType)10, (ZombieType)210 } },
        { 7, new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)17, (ZombieType)16, (ZombieType)20 } },
        { 8, new List<ZombieType> { (ZombieType)19, (ZombieType)59, (ZombieType)17, (ZombieType)16, (ZombieType)20, (ZombieType)14 } },
        { 9, new List<ZombieType> { (ZombieType)19, (ZombieType)61, (ZombieType)16, (ZombieType)18, (ZombieType)14, (ZombieType)15 } },
        { 10, new List<ZombieType> { (ZombieType)28, (ZombieType)24, (ZombieType)4, (ZombieType)26 } },
        { 11, new List<ZombieType> { (ZombieType)75, (ZombieType)30, (ZombieType)29, (ZombieType)26, (ZombieType)27 } },
        { 12, new List<ZombieType> { (ZombieType)75, (ZombieType)30, (ZombieType)119, (ZombieType)113 } },
        { 13, new List<ZombieType> { (ZombieType)33, (ZombieType)32, (ZombieType)45, (ZombieType)31, (ZombieType)36, (ZombieType)69 } },
        { 14, new List<ZombieType> { (ZombieType)72, (ZombieType)34, (ZombieType)63, (ZombieType)112, (ZombieType)39, (ZombieType)40 } },
        { 15, new List<ZombieType> { (ZombieType)36, (ZombieType)39, (ZombieType)40 } },
        { 16, new List<ZombieType> { (ZombieType)109, (ZombieType)66, (ZombieType)78, (ZombieType)61, (ZombieType)70 } },
        { 17, new List<ZombieType> { (ZombieType)36, (ZombieType)124, (ZombieType)122, (ZombieType)123, (ZombieType)39 } },
        { 18, new List<ZombieType> { (ZombieType)124, (ZombieType)122, (ZombieType)40 } },
        { 19, new List<ZombieType> { (ZombieType)82, (ZombieType)10, (ZombieType)16, (ZombieType)18, (ZombieType)15 } },
        { 20, new List<ZombieType> { (ZombieType)75, (ZombieType)30, (ZombieType)26, (ZombieType)34, (ZombieType)68 } },
        { 21, new List<ZombieType> { (ZombieType)63 } }
    };

    public static readonly Dictionary<int, List<ZombieType>> WaterSpawns = new Dictionary<int, List<ZombieType>>
    {
        { 1, new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)17 } },
        { 2, new List<ZombieType> { (ZombieType)87, (ZombieType)108, (ZombieType)20, (ZombieType)19 } },
        { 3, new List<ZombieType> { (ZombieType)15, (ZombieType)108, (ZombieType)20, (ZombieType)19, (ZombieType)210 } },
        { 4, new List<ZombieType> { (ZombieType)19, (ZombieType)28, (ZombieType)24, (ZombieType)17, (ZombieType)64 } },
        { 5, new List<ZombieType> { (ZombieType)19, (ZombieType)28, (ZombieType)24, (ZombieType)27, (ZombieType)10, (ZombieType)25, (ZombieType)32 } },
        { 6, new List<ZombieType> { (ZombieType)19, (ZombieType)75, (ZombieType)30, (ZombieType)113, (ZombieType)10, (ZombieType)26, (ZombieType)210 } },
        { 7, new List<ZombieType> { (ZombieType)55, (ZombieType)47, (ZombieType)56, (ZombieType)27, (ZombieType)14 } },
        { 8, new List<ZombieType> { (ZombieType)85, (ZombieType)111, (ZombieType)62, (ZombieType)27, (ZombieType)14 } },
        { 9, new List<ZombieType> { (ZombieType)85, (ZombieType)227, (ZombieType)57, (ZombieType)113, (ZombieType)14, (ZombieType)131 } },
        { 10, new List<ZombieType> { (ZombieType)55, (ZombieType)49, (ZombieType)50, (ZombieType)27, (ZombieType)71 } },
        { 11, new List<ZombieType> { (ZombieType)85, (ZombieType)51, (ZombieType)53, (ZombieType)27, (ZombieType)83, (ZombieType)71 } },
        { 12, new List<ZombieType> { (ZombieType)49, (ZombieType)53, (ZombieType)113, (ZombieType)83, (ZombieType)71 } },
        { 13, new List<ZombieType> { (ZombieType)33, (ZombieType)32, (ZombieType)45, (ZombieType)31, (ZombieType)36, (ZombieType)76, (ZombieType)71 } },
        { 14, new List<ZombieType> { (ZombieType)72, (ZombieType)34, (ZombieType)63, (ZombieType)112, (ZombieType)76, (ZombieType)40, (ZombieType)88 } },
        { 15, new List<ZombieType> { (ZombieType)36, (ZombieType)76, (ZombieType)40 } },
        { 16, new List<ZombieType> { (ZombieType)109, (ZombieType)126, (ZombieType)127, (ZombieType)129, (ZombieType)27, (ZombieType)227 } },
        { 17, new List<ZombieType> { (ZombieType)118, (ZombieType)114, (ZombieType)113, (ZombieType)131, (ZombieType)104 } },
        { 18, new List<ZombieType> { (ZombieType)126, (ZombieType)227, (ZombieType)113 } },
        { 19, new List<ZombieType> { (ZombieType)10, (ZombieType)16, (ZombieType)18, (ZombieType)15, (ZombieType)29, (ZombieType)76 } },
        { 20, new List<ZombieType> { (ZombieType)14, (ZombieType)30, (ZombieType)34, (ZombieType)71, (ZombieType)68 } },
        { 21, new List<ZombieType> { (ZombieType)63 } }
    };

    internal static bool IsActive => GameAPP.theBoardType == (int)LevelType.Survival
        && GameAPP.theBoardLevel == (int)SurvivalLevel.CustomTravel;

    protected override SurvivalLevel Level => SurvivalLevel.CustomTravel;
    public override int MaxWave => 20;
    public override string Name { get; set; } = "定制旅行";

    public override SceneType SceneType
    {
        get => ResolveScene(TravelMgr.Instance, TravelMgr.Instance?.EntryRound ?? 1);
        set { }
    }

    private static int RouteRound(TravelMgr manager, int round)
    {
        int limit = manager?.data?.travelProcess == TravelProcess.Fast ? 7 : 21;
        round = Mathf.Clamp(round, 1, limit);
        return limit == 7 ? round * 3 : round;
    }

    internal static SceneType ResolveScene(TravelMgr manager, int round)
    {
        var scenes = manager?.TravelPackage?.LandRoute == false ? WaterScenes : LandScenes;
        return scenes[(RouteRound(manager, round) - 1) / 3 + 1];
    }

    public override List<ZombieType> SpawnZombies
    {
        get
        {
            var manager = TravelMgr.Instance;
            int round = RouteRound(manager, Board.Instance?.theCurrentSurvivalRound ?? 1);
            var spawns = manager?.TravelPackage?.LandRoute == false ? WaterSpawns : LandSpawns;
            var zombies = new List<ZombieType>(spawns[round]);
            if (manager?.TravelPackage?.Spawns?.TryGetValue(round, out var routeSpawns) == true)
                zombies.AddRange(routeSpawns);
            if (manager?.data?.travelDebuffs == null) return zombies;
            if (round % 3 == 0)
            {
                if (round >= 15) zombies.Add(manager.data.routeBossType);
                foreach (var debuff in TravelHelper.LeaderAppear)
                    if (manager.data.travelDebuffs.Contains(debuff)
                        && TravelDictionary.debuffData.TryGetValue(debuff, out var entry))
                        zombies.Add(entry.Item2);
            }
            foreach (var debuff in manager.data.travelDebuffs)
            {
                switch ((int)debuff)
                {
                    case 2003: zombies.Add((ZombieType)246); break;
                    case 2000: zombies.Add((ZombieType)241); break;
                    case 2001: zombies.Add((ZombieType)242); break;
                    case 2002: zombies.Add((ZombieType)245); break;
                    case 18: zombies.Add((ZombieType)201); break;
                    case 2004: zombies.Add((ZombieType)252); break;
                    case 2005: zombies.Add((ZombieType)257); break;
                    case 2006: zombies.Add((ZombieType)262); break;
                }
            }
            return zombies.Distinct().ToList();
        }
        set { }
    }

    public TravelLevelData() { }

    public override void OnAnimUIOver(Board board)
    {
        base.OnAnimUIOver(board);
        var tm = TravelMgr.Instance;
        if (board == null || board.theCurrentSurvivalRound != 1) return;
        if (tm?.data == null || tm.data.Invest || tm.data.temp_round == 1) return;
        if (UIResourcesLoader.Push<MultipleChoiceMenu>(UIType.MultipleChoiceMenu, out var menu) != null)
        {
            menu.RegisterWindow(3);
            menu.SetCancelable(false);
            menu.SetRefreshable(false);
            bool selected = false;
            void SelectBlessing(Action apply)
            {
                if (selected || Board.Instance != board || TravelMgr.Instance != tm) return;
                selected = true;
                tm.data.temp_round = 1;
                apply();
                menu.PopMenu();
            }

            menu.RegisterOption("机械护卫", "立即获得4个超级机械保龄球坚果，初始拥有64万血量，可以为3x3植物替伤", () =>
                SelectBlessing(() => SpawnGuardians(board)), PlantType.SuperMachineNut,
                previewSprite: Round17MenuBindings.GetPlantPortrait((int)PlantType.SuperMachineNut));
            menu.RegisterOption("至极手速", "获得旅行词条【至极手速】，使用手套移动植物不再消耗冷却", () =>
                SelectBlessing(() => tm.GetNormalBuff(AdvBuff.至极手速)), PlantType.Nothing);
            menu.RegisterOption("积分多多", "额外获得6000初始积分，可在商店中用于购买词条", () =>
                SelectBlessing(() => board.GetPoint(6000f)), (PlantType)234);
        }
    }

    private static void SpawnGuardians(Board board)
    {
        var factory = CreatePlant.Instance;
        if (factory == null) return;

        const int column = 0;
        const int seedType = (int)PlantType.SuperMachineNut;
        int placed = 0;
        for (int row = 0; row < board.roadNum && placed < 4; row++)
        {
            if (!factory.CheckBox(column, row, seedType)) continue;
            var unit = factory.SetPlant(column, row, seedType);
            if (unit == null || !unit.TryGetComponent<SuperMachineNut>(out var guardian)) continue;
            guardian.thePlantMaxHealth = guardian.thePlantHealth = 640000;
            guardian.UpdateText();
            placed++;
        }
    }

    public override void ReinforcePlant(Plant plant)
    {
        base.ReinforcePlant(plant);
        if (plant != null && TravelMgr.Instance?.HasNormalBuff((int)AdvBuff.强力打击) == true)
            EvoCompatExtensions.ModifyDamage(plant, PlantDamageAdder.TravelNormalBuff, 0.2f);
    }

    public override void ReinforceZombie(Zombie zombie)
    {
        base.ReinforceZombie(zombie);
        if (zombie != null && !zombie.isMindControlled) TravelMgr.Instance?.ReinforceZombie(zombie);
    }

    public override void OnBoardAwake(Board board)
    {
        base.OnBoardAwake(board);
        if (board == null) return;
        var travel = TravelMgr.Instance?.data;
        board.theCurrentSurvivalRound = Mathf.Max(1, TravelMgr.Instance?.EntryRound ?? 1);
        board.isTravel = true;
        board.boardTag.isTravel = true;
        board.boardTag.enableTravelPlant = true;
        board.boardTag.enableTravelBuff = true;
        switch (travel?.travelProcess)
        {
            case TravelProcess.Fast: board.theSurvivalMaxRound = 7; break;
            case TravelProcess.Round: board.theSurvivalMaxRound = 22; break;
            case TravelProcess.Endless: board.theSurvivalMaxRound = int.MaxValue; break;
            default: board.theSurvivalMaxRound = 21; break;
        }
        board.isEndless = travel?.travelProcess == TravelProcess.Endless;
        board.boardTag.isEndless = board.isEndless;
    }
}
