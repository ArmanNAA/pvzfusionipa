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

public class Synergy_前线壁垒 : BaseSynergyData
{
    public Synergy_前线壁垒()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 1, Value = 0.05f, Description = "我方小队获得5%伤害减免" },
            new SynergyLevelData { ActiveCount = 2, Value = 0.1f, Description = "10%伤害减免" },
            new SynergyLevelData { ActiveCount = 3, Value = 0.15f, Description = "15%伤害减免" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)14;
    }
    public override void OnBoardStart(Board board)
    {
        var d = GetData();
        if (d != null && TravelMgr.Instance != null)
            TravelMgr.Instance.damageReduction += d.Value;
    }
}
