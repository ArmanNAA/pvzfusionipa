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

public class Synergy_阳光财团 : BaseSynergyData
{
    public Synergy_阳光财团()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 2, Value = 10000f, Description = "阳光、金币上限增加10000，获取效率增加40%" },
            new SynergyLevelData { ActiveCount = 4, Value = 30000f, Description = "20000上限，80%效率" },
            new SynergyLevelData { ActiveCount = 6, Value = 50000f, Description = "30000上限，120%效率" },
            new SynergyLevelData { ActiveCount = 8, Value = 40000f, Description = "40000上限，160%效率" },
            new SynergyLevelData { ActiveCount = 10, Value = 500000f, Description = "50000上限，200%效率" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)11;
    }
    public override void OnBoardStart(Board board)
    {
        var d = GetData();
        if (board == null || d == null) return;
        int addMax = (int)d.Value;
        board.maxSun += addMax;
        board.maxMoney += addMax;
        float eff = d.Value * 4e-5f;
        board.sunEfficiency += eff;
        board.moneyEfficiency += eff;
    }
}
