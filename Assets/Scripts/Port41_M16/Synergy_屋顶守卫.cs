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

public class Synergy_屋顶守卫 : BaseSynergyData
{
    public Synergy_屋顶守卫()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 2, Value = 0.2f, Description = "羁绊队员获得20%速度增幅" },
            new SynergyLevelData { ActiveCount = 4, Value = 0.4f, Description = "40%速度增幅" },
            new SynergyLevelData { ActiveCount = 6, Value = 0.6f, Description = "60%速度增幅" },
            new SynergyLevelData { ActiveCount = 8, Value = 1f, Description = "100%速度增幅" },
            new SynergyLevelData { ActiveCount = 11, Value = 1.5f, Description = "200%速度增幅" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)5;
    }
    public override void OnBoardStart(Board board)
    {
        var d = GetData();
        if (d == null || TravelMgr.Instance == null || TravelMgr.Instance.data == null) return;
        if (plantsContained != null)
        {
            foreach (var pt in plantsContained)
                TravelMgr.Instance.data.AddSpeed(pt, d.Value);
        }
        foreach (var p in Lawnf.GetAllPlants(board))
        {
            if (p != null) ReinforcePlant(board, p);
        }
    }
    public override void ReinforcePlant(Board board, Plant plant)
    {
        if (plant == null || TravelMgr.Instance == null || TravelMgr.Instance.data == null) return;
        float speed = TravelMgr.Instance.data.GetSpeed((PlantType)plant.thePlantType);
        if (speed == 0f) return;
        plant.thePlantSpeed += plant.thePlantSpeed * speed;
        plant.AddAttributeSpeed(plant.GetAttributeSpeed() * speed);
        plant.attackSpeedAdder += speed;
    }
}
