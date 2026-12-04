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

public class Synergy_前院守卫 : BaseSynergyData
{
    public Synergy_前院守卫()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 2, Value = 0.5f, Description = "羁绊队员获得50%独立伤害增幅" },
            new SynergyLevelData { ActiveCount = 4, Value = 0.8f, Description = "80%独立伤害增幅" },
            new SynergyLevelData { ActiveCount = 7, Value = 1.2f, Description = "120%独立伤害增幅" },
            new SynergyLevelData { ActiveCount = 10, Value = 2f, Description = "200%独立伤害增幅" },
            new SynergyLevelData { ActiveCount = 14, Value = 3f, Description = "300%独立伤害增幅" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)1;
    }
    public override void OnBoardStart(Board board)
    {
        var d = GetData();
        ApplyBoardDamage(board, d?.Value ?? 0f);
    }
}
