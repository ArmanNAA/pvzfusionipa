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

[Serializable]
public class AdvantureData
{
    public static AdvantureData Instance => AdvantureConfig.data;
    public static bool GetResult(int level, int star) => Instance != null && Instance.GetResult((AdvantureLevel)level, (MissionResult)star);
    private static readonly HashSet<AdvantureLevel> EndlessLevel = new HashSet<AdvantureLevel>
    {
        AdvantureLevel.PoolEndless,
    };

    private static readonly Dictionary<AdvantureLevel, int> _levelStarMap = new Dictionary<AdvantureLevel, int>
    {
        { AdvantureLevel.Day_sub1, 1 }, { AdvantureLevel.Day_sub2, 2 }, { AdvantureLevel.Day_sub3, 3 }, { AdvantureLevel.Day_sub4, 3 }, { AdvantureLevel.Day_sub5, 4 }, { AdvantureLevel.Day_sub6, 5 },
        { AdvantureLevel.Night_sub1, 1 }, { AdvantureLevel.Night_sub2, 2 }, { AdvantureLevel.Night_sub3, 3 }, { AdvantureLevel.Night_sub4, 3 }, { AdvantureLevel.Night_sub5, 4 }, { AdvantureLevel.Night_sub6, 5 },
        { AdvantureLevel.Pool_sub1, 1 }, { AdvantureLevel.Pool_sub2, 2 }, { AdvantureLevel.Pool_sub3, 3 }, { AdvantureLevel.Pool_sub4, 3 }, { AdvantureLevel.Pool_sub5, 4 }, { AdvantureLevel.Pool_sub6, 5 },
        { AdvantureLevel.NightPool_sub1, 1 }, { AdvantureLevel.NightPool_sub2, 2 }, { AdvantureLevel.NightPool_sub3, 3 }, { AdvantureLevel.NightPool_sub4, 3 }, { AdvantureLevel.NightPool_sub5, 4 }, { AdvantureLevel.NightPool_sub6, 5 },
        { AdvantureLevel.Roof_sub1, 1 }, { AdvantureLevel.Roof_sub2, 2 }, { AdvantureLevel.Roof_sub3, 3 }, { AdvantureLevel.Roof_sub4, 3 }, { AdvantureLevel.Roof_sub5, 4 }, { AdvantureLevel.Roof_sub6, 5 },
        { AdvantureLevel.Snow_sub1, 1 }, { AdvantureLevel.Snow_sub2, 2 }, { AdvantureLevel.Snow_sub3, 3 }, { AdvantureLevel.Snow_sub4, 3 }, { AdvantureLevel.Snow_sub5, 4 }, { AdvantureLevel.Snow_sub6, 5 },
    };

    public List<AdvantureLevel> levelCompletedHard = new List<AdvantureLevel>();
    public List<AdvantureLevel> levelCompleted = new List<AdvantureLevel>();
    public List<MissionData> missionDatas = new List<MissionData>();
    public List<TalentType> talents = new List<TalentType>();
    public HashSet<TalentType> _talents = new HashSet<TalentType>();
    public bool hardMode;
    public int gameDifficulty;
    public PlantDevelopData plantDevelopData = new PlantDevelopData();
    public int enpowerStarCount;
    public int enpowerStarCount_hard;

    public int RestStar => GetStars() - GetUsedStars();

    public AdvantureData()
    {
        OnInit();
    }

    public bool CheckTalent(TalentType talentType)
    {
        if (GameAPP.theBoardType != 10) return false;
        return _talents != null && _talents.Contains(talentType);
    }

    private int GetLevelStar(AdvantureLevel level)
    {
        return _levelStarMap.TryGetValue(level, out int s) ? s : 0;
    }

    public bool GetResult(AdvantureLevel missionLevel, MissionResult matchResult)
    {
        if (GameAPP.theBoardType != 10 || missionDatas == null) return false;
        for (int i = 0; i < missionDatas.Count; i++)
        {
            var m = missionDatas[i];
            if (m != null && m.level == missionLevel && m.result == matchResult)
                return true;
        }
        return false;
    }

    public int GetSceneStars(SceneType sceneType)
    {
        var prefixes = new Dictionary<SceneType, string>
        {
            { SceneType.Day, "Day_sub" },
            { SceneType.Night, "Night_sub" },
            { SceneType.Pool, "Pool_sub" },
            { SceneType.NightPool, "NightPool_sub" },
            { SceneType.Roof, "Roof_sub" },
            { SceneType.Snow, "Snow_sub" },
        };
        if (!prefixes.TryGetValue(sceneType, out string prefix) || levelCompleted == null)
            return 0;
        int sum = 0;
        for (int i = 0; i < levelCompleted.Count; i++)
        {
            var lv = levelCompleted[i];
            if (lv.ToString().StartsWith(prefix, StringComparison.Ordinal) && _levelStarMap.TryGetValue(lv, out int star))
                sum += star;
        }
        return sum;
    }

    public int GetStars()
    {
        if (levelCompleted == null) return 0;
        int sum = 0;
        for (int i = 0; i < levelCompleted.Count; i++)
        {
            if (_levelStarMap.TryGetValue(levelCompleted[i], out int star))
                sum += star;
        }
        return sum;
    }

    public void GetTalent(TalentType talentType)
    {
        if (talents == null) talents = new List<TalentType>();
        if (!talents.Contains(talentType))
            talents.Add(talentType);
        _talents = new HashSet<TalentType>(talents);
    }

    private int GetUsedStars()
    {
        if (talents == null || AdvantureStarMenu.talentDatas == null) return 0;
        int sum = 0;
        for (int i = 0; i < talents.Count; i++)
        {
            int tid = (int)talents[i];
            for (int j = 0; j < AdvantureStarMenu.talentDatas.Count; j++)
            {
                var td = AdvantureStarMenu.talentDatas[j];
                if (td != null && td.id == tid)
                    sum += td.cost;
            }
        }
        return sum;
    }

    public static bool IsEndless(AdvantureLevel level)
    {
        return EndlessLevel != null && EndlessLevel.Contains(level);
    }

    public void MissonComplete(AdvantureLevel missionLevel, MissionResult matchResult)
    {
        if (missionDatas == null) missionDatas = new List<MissionData>();
        for (int i = 0; i < missionDatas.Count; i++)
        {
            var m = missionDatas[i];
            if (m != null && m.level == missionLevel)
            {
                m.result = matchResult;
                if (m.unlockedResult == null) m.unlockedResult = new List<MissionResult>();
                if (!m.unlockedResult.Contains(matchResult))
                    m.unlockedResult.Add(matchResult);
                return;
            }
        }
        missionDatas.Add(new MissionData
        {
            level = missionLevel,
            result = matchResult,
            unlockedResult = new List<MissionResult> { matchResult },
        });
    }

    public void OnInit()
    {
        talents ??= new List<TalentType>();
        levelCompleted ??= new List<AdvantureLevel>();
        levelCompletedHard ??= new List<AdvantureLevel>();
        missionDatas ??= new List<MissionData>();
        plantDevelopData ??= new PlantDevelopData();
        plantDevelopData.UpdateDics();
        _talents = new HashSet<TalentType>(talents);
    }

    public void RemoveTalent(TalentType talentType)
    {
        if (talents != null) talents.Remove(talentType);
        _talents = talents != null ? new HashSet<TalentType>(talents) : new HashSet<TalentType>();
    }
}
