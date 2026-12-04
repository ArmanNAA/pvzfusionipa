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

public class AdvantureConfig
{
    public static AdvantureData data = new AdvantureData();
    public static Dictionary<AdvantureLevel, ILevelStrategy> _levelStrategies = new Dictionary<AdvantureLevel, ILevelStrategy>();
    private static readonly Dictionary<PlantType, AdvantureLevel> unlockLevels = new Dictionary<PlantType, AdvantureLevel>
    {
        { (PlantType)39, (AdvantureLevel)65 }, { (PlantType)38, (AdvantureLevel)64 }, { (PlantType)37, (AdvantureLevel)63 }, { (PlantType)33, (AdvantureLevel)62 }, { (PlantType)36, (AdvantureLevel)61 },
        { (PlantType)35, (AdvantureLevel)54 }, { (PlantType)31, (AdvantureLevel)53 }, { (PlantType)30, (AdvantureLevel)52 }, { (PlantType)29, (AdvantureLevel)51 }, { (PlantType)28, (AdvantureLevel)50 }, { (PlantType)27, (AdvantureLevel)49 },
        { (PlantType)26, (AdvantureLevel)42 }, { (PlantType)24, (AdvantureLevel)41 }, { (PlantType)23, (AdvantureLevel)40 }, { (PlantType)22, (AdvantureLevel)39 }, { (PlantType)21, (AdvantureLevel)38 }, { (PlantType)20, (AdvantureLevel)37 },
        { (PlantType)19, (AdvantureLevel)30 }, { (PlantType)17, (AdvantureLevel)29 }, { (PlantType)16, (AdvantureLevel)28 }, { (PlantType)15, (AdvantureLevel)27 }, { (PlantType)14, (AdvantureLevel)26 }, { (PlantType)13, (AdvantureLevel)25 },
        { (PlantType)12, (AdvantureLevel)18 }, { (PlantType)11, (AdvantureLevel)17 }, { (PlantType)10, (AdvantureLevel)16 }, { (PlantType)9, (AdvantureLevel)15 }, { (PlantType)8, (AdvantureLevel)14 }, { (PlantType)7, (AdvantureLevel)13 },
        { (PlantType)6, (AdvantureLevel)6 }, { (PlantType)5, (AdvantureLevel)5 }, { (PlantType)4, (AdvantureLevel)4 }, { (PlantType)3, (AdvantureLevel)3 }, { (PlantType)2, (AdvantureLevel)2 }, { (PlantType)1, (AdvantureLevel)1 }, { (PlantType)0, (AdvantureLevel)0 },
        { (PlantType)254, (AdvantureLevel)7 }, { (PlantType)1027, (AdvantureLevel)9 }, { (PlantType)256, (AdvantureLevel)10 },
        { (PlantType)239, (AdvantureLevel)19 }, { (PlantType)1070, (AdvantureLevel)21 }, { (PlantType)250, (AdvantureLevel)22 },
        { (PlantType)253, (AdvantureLevel)31 }, { (PlantType)18, (AdvantureLevel)33 }, { (PlantType)1060, (AdvantureLevel)34 },
        { (PlantType)245, (AdvantureLevel)43 }, { (PlantType)25, (AdvantureLevel)45 }, { (PlantType)1067, (AdvantureLevel)46 },
        { (PlantType)244, (AdvantureLevel)55 }, { (PlantType)32, (AdvantureLevel)57 }, { (PlantType)1120, (AdvantureLevel)58 },
        { (PlantType)233, (AdvantureLevel)69 }, { (PlantType)1247, (AdvantureLevel)70 },
    };

    static AdvantureConfig()
    {
        InitializeStrategies();
    }

    public AdvantureConfig()
    {
    }

    public static void Advanture2Setting(Board board, AdvantureLevel level)
    {
        if (board == null) return;
        if (board.config == null) board.config = new BoardConfig();
        if (board.boardData == null) board.boardData = new BoardData { board = board };
        board.config.zombieHealthMultiplier = 1f;
        if (_levelStrategies != null && _levelStrategies.TryGetValue(level, out var strat) && strat != null)
            strat.SetupBoard(board);
        int num = ((int)level - 1) / 12 + 1;
        if ((int)level > 1000 && data != null)
            num = data.gameDifficulty;
        if (data != null && data.hardMode)
        {
            board.boardTag.disableMower = true;
            num += 2;
        }
        int key = (int)level == 22 ? 0 : num;
        if (!board.boardTag.isEndless)
            board.boardData.zombieLevelDic = ZombieLevelDictionary.GetZombieLevelProbabilitySmart(key);
        else
            board.boardData.zombieLevelDic = new Dictionary<int, int> { { key, 100 } };

        if (data != null)
        {
            if (data.GetResult((AdvantureLevel)14, MissionResult.First)) board.timeUntilNextWave += 5f;
            if (data.GetResult((AdvantureLevel)16, MissionResult.First)) board.config.waveInterval += 5f;
            if (data.GetResult((AdvantureLevel)38, MissionResult.Second)) board.AddLightLevel(1);
            if (data.GetResult((AdvantureLevel)39, MissionResult.First)) board.config.zombieHealthMultiplier *= 0.8f;
            if (data.GetResult((AdvantureLevel)54, MissionResult.First)) board.GetMoney(3000f, false);
        }

        var mgr = board.gameObject.AddComponent<AdvantureManager>();
        if (mgr != null)
        {
            mgr.mission = GetMission(board, level);
            mgr.board = board;
            mgr.hardMode = data != null && data.hardMode;
        }
    }

    public static bool CheckPlantUnlock(PlantType plantType)
    {
        if (!unlockLevels.TryGetValue(plantType, out var reqLevel))
            return true;
        if (reqLevel == AdvantureLevel.Default)
            return true;
        return data != null && data.levelCompleted != null && data.levelCompleted.Contains(reqLevel);
    }

    public static PlantType GetBasicPlantType(AdvantureLevel level)
    {
        if (_levelStrategies != null && _levelStrategies.TryGetValue(level, out var s) && s != null)
            return s.GetBasePlant();
        return (PlantType)1;
    }

    public static List<PlantType> GetConveyPlants(AdvantureLevel level)
    {
        if (_levelStrategies != null && _levelStrategies.TryGetValue(level, out var s) && s != null)
            return s.GetConveyPlants();
        return new List<PlantType> { (PlantType)0 };
    }

    public static int GetMaxWave(AdvantureLevel level)
    {
        if (_levelStrategies != null && _levelStrategies.TryGetValue(level, out var s) && s != null)
            return s.GetMaxWave();
        return 10;
    }

    private static AdvantureMission GetMission(Board board, AdvantureLevel level)
    {
        if (_levelStrategies != null && _levelStrategies.TryGetValue(level, out var s) && s != null)
            return s.CreateMission(board);
        return null;
    }

    public static List<PlantType> GetRandomPlantTypes(AdvantureLevel level)
    {
        if (_levelStrategies != null && _levelStrategies.TryGetValue(level, out var s) && s != null)
            return s.GetRandomPlantTypes();
        return new List<PlantType> { (PlantType)0 };
    }

    public static SceneType GetSceneType(AdvantureLevel level)
    {
        if (_levelStrategies != null && _levelStrategies.TryGetValue(level, out var s) && s != null)
            return s.GetSceneType();
        return SceneType.Day;
    }

    public static List<ZombieType> GetZombieTypes(AdvantureLevel level)
    {
        if (_levelStrategies != null && _levelStrategies.TryGetValue(level, out var s) && s != null)
            return s.GetZombieTypes();
        return new List<ZombieType> { (ZombieType)0 };
    }

    private static void InitializeStrategies()
    {
        _levelStrategies = new Dictionary<AdvantureLevel, ILevelStrategy>();
        var iface = typeof(ILevelStrategy);
        var types = typeof(AdvantureConfig).Assembly.GetTypes()
            .Where(t => iface.IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);
        foreach (var t in types)
        {
            try
            {
                if (Activator.CreateInstance(t) is ILevelStrategy strategy)
                    _levelStrategies[strategy.GetLevel()] = strategy;
            }
            catch (Exception)
            {
            }
        }
    }

    public static bool IsAutoChess()
    {
        return GameAPP.theBoardType == 10 && GameAPP.theBoardLevel == 2026;
    }

    public static void LoadData(AdvantureData advantureData)
    {
        data = advantureData ?? new AdvantureData();
        data.OnInit();
    }

    public static bool MixLimit(PlantType plantType)
    {
        int id = (int)plantType;
        if (data == null || data.talents == null) return false;
        switch (id)
        {
            case 1005:
            case 1013:
                return !data.talents.Contains(TalentType.超级_白天);
            case 1026:
            case 1046:
                return !data.talents.Contains(TalentType.超级_黑夜);
            case 1052:
            case 1066:
                return !data.talents.Contains(TalentType.超级_泳池);
            case 1104:
            case 1110:
                return !data.talents.Contains(TalentType.超级_浓雾);
            case 1126:
            case 1148:
                return !data.talents.Contains(TalentType.超级_屋顶);
            default:
                return false;
        }
    }

    public static void PreSelectCard(InitBoard board)
    {
        if (_levelStrategies != null && _levelStrategies.TryGetValue((AdvantureLevel)GameAPP.theBoardLevel, out var s) && s != null)
            s.InitCard(board);
    }

    public static void SetMissionDescription(AdvantureMission mission, AdvantureLevel level)
    {
        if (mission == null) return;
        mission.description = mission.single ? "" : "请选择一个任务完成\n";
        if (_levelStrategies != null && _levelStrategies.TryGetValue(level, out var s) && s != null)
        {
            string d1 = s.GetMissionDescription(MissionResult.First);
            string a1 = s.GetMissionAwardDescription(MissionResult.First);
            if (!string.IsNullOrEmpty(d1)) mission.description += d1;
            if (!string.IsNullOrEmpty(a1))
            {
                mission.complete1 = a1;
                mission.description += "\n<color=yellow>奖励：" + a1 + "</color>\n";
            }
            string d2 = s.GetMissionDescription(MissionResult.Second);
            string a2 = s.GetMissionAwardDescription(MissionResult.Second);
            if (!string.IsNullOrEmpty(d2)) mission.description += d2;
            if (!string.IsNullOrEmpty(a2))
            {
                mission.complete2 = a2;
                mission.description += "\n<color=yellow>奖励：" + a2 + "</color>";
            }
        }
    }

    public static void SubmitPlantConfig(AdvantureMission mission, PlantType needType, int needCount, MissionResult result)
    {
        if (mission == null) return;
        mission.needSubmitCount = needCount;
        mission.onSubmit = () =>
        {
            var board = mission.board;
            if (board == null || board != Board.Instance || mission.end || mission.complete
                || mission.result != MissionResult.Nothing)
                return (MissionResult.Nothing, 0);

            int remaining = needCount - mission.submitCount;
            int submitted = 0;
            var plants = Lawnf.GetPlants(needType, board);
            for (int i = plants.Count - 1; i >= 0 && submitted < remaining; i--)
            {
                var plant = plants[i];
                if (plant == null || plant.board != board || plant.thePlantHealth <= 0) continue;
                plant.Die(0);
                submitted++;
            }
            return (result, submitted);
        };
    }

    internal static HashSet<CardUI> GetMissionCards(Board board)
    {
        if (board == null || board != Board.Instance || board.theInGameUI == null
            || !board.theInGameUI.TryGetComponent<InGameUI>(out var hud))
            return null;
        return hud.cards != null && hud.cards.Any(card => card != null) ? hud.cards : null;
    }

    public static bool TryGetRandomZombieTypes(AdvantureLevel level, out List<ZombieType> zombieTypes)
    {
        zombieTypes = new List<ZombieType>();
        if (_levelStrategies != null && _levelStrategies.TryGetValue(level, out var s) && s != null)
        {
            zombieTypes = s.GetRandomZombieTypes();
            return zombieTypes != null && zombieTypes.Count > 0;
        }
        return false;
    }
}
