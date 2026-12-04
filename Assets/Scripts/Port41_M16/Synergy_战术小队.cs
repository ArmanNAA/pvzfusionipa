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

public class Synergy_战术小队 : BaseSynergyData
{
    public Synergy_战术小队()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 2, Value = 0.1f, Description = "我方小队获得10%积分获取加成，每轮开始获得1次免费刷新" },
            new SynergyLevelData { ActiveCount = 4, Value = 0.2f, Description = "20%积分获取加成，2次免费刷新" },
            new SynergyLevelData { ActiveCount = 6, Value = 0.4f, Description = "40%积分获取加成，3次免费刷新" },
            new SynergyLevelData { ActiveCount = 8, Value = 0.6f, Description = "60%积分获取加成，4次免费刷新" },
            new SynergyLevelData { ActiveCount = 11, Value = 1f, Description = "100%积分获取加成，5次免费刷新" },
            new SynergyLevelData { ActiveCount = 15, Value = 2f, Description = "200%积分获取加成，8次免费刷新" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)4;
    }
    public override void OnBoardStart(Board board)
    {
        var d = GetData();
        if (d == null || TravelMgr.Instance == null || TravelMgr.Instance.data == null) return;
        TravelMgr.Instance.data.pointsBonus += d.Value;
        TravelMgr.Instance.data.extraRefreshCount += d.ActiveCount / 2;
    }
}
