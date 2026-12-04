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

public class Day4Strategy : BaseLevelStrategy
{
    public Day4Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)4;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)3;
    public override SceneType GetSceneType() => (SceneType)0;
    public override string GetLevelName() => "星辉白天：第4关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)3 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "破坏者：使用豌豆坚果造成10000点伤害（可以在暂停界面-统计数据查看已造成伤害）" : (result == MissionResult.Second ? "居安思危：提交5个樱桃坚果" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "坚果类植物获得100%伤害加成" : (result == MissionResult.Second ? "僵尸的爆炸樱桃子弹伤害降至300，且不再溅射" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () =>
        {
            if (board != null && board.EnsureDamageReporter().GetDamage((PlantType)1004) >= 10000L)
                return MissionResult.First;
            return MissionResult.Nothing;
        };
        AdvantureConfig.SubmitPlantConfig(mission, (PlantType)1003, 5, MissionResult.Second);
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
