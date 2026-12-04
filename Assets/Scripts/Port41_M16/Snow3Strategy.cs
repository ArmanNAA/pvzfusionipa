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

public class Snow3Strategy : BaseLevelStrategy
{
    public Snow3Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)63;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)33;
    public override SceneType GetSceneType() => (SceneType)18;
    public override string GetLevelName() => "星辉雪原：第3关";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)55, (ZombieType)49, (ZombieType)50 };
    public override string GetMissionDescription(MissionResult result) => result == MissionResult.First ? "坚盾如铁：使用钢叶草护盾缓和10000点伤害" : (result == MissionResult.Second ? "爆发输出：使用钢叶草在1秒内造成1000伤害" : "");
    public override string GetMissionAwardDescription(MissionResult result) => result == MissionResult.First ? "钢叶草的护盾上限翻倍，护盾获取效率翻倍" : (result == MissionResult.Second ? "钢叶草攻击群怪时伤害不再衰减" : "");
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };

        mission.target = () =>
        {
            if (mission.Count >= 10000) return MissionResult.First;
            if (board == null) return MissionResult.Nothing;
            long damage = board.EnsureDamageReporter().GetDamage(GetBasePlant());
            return mission.HasOneSecondGain(damage, 1000) ? MissionResult.Second : MissionResult.Nothing;
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
