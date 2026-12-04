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

public class Synergy_爽快射击 : BaseSynergyData
{
    private float speeder;
    private readonly Dictionary<PlantType, float> restSpeed = new Dictionary<PlantType, float>();

    public Synergy_爽快射击()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 2, Value = 0.001f, Value2 = 0.3f, Description = "羁绊队员每次射击，获得0.001固定速度增幅，最高叠加到基础速度的0.3倍" },
            new SynergyLevelData { ActiveCount = 4, Value = 0.002f, Value2 = 0.6f, Description = "0.002固定速度增幅， 0.6倍上限" },
            new SynergyLevelData { ActiveCount = 6, Value = 0.003f, Value2 = 0.9f, Description = "0.003固定速度增幅，0.9倍上限" },
            new SynergyLevelData { ActiveCount = 8, Value = 0.005f, Value2 = 1.5f, Description = "0.005固定速度增幅，1.5倍上限" },
            new SynergyLevelData { ActiveCount = 11, Value = 0.01f, Value2 = 2.25f, Description = "0.01固定速度增幅，2.25倍上限" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)8;
    }
    public override void OnBoardStart(Board board)
    {
        var d = GetData();
        ListenWithData(GameEvent.OnPlantShoot, OnPlantShoot);
        restSpeed.Clear();
        if (d == null) return;
        speeder = d.Value;
        if (plantsContained != null)
        {
            foreach (var pt in plantsContained)
                restSpeed[pt] = d.Value2;
        }
    }
    private void OnPlantShoot(object obj)
    {
        if (!(obj is Plant p)) return;
        var pt = (PlantType)p.thePlantType;
        if (restSpeed.TryGetValue(pt, out float rem) && rem > 0f)
        {
            p.AddSpeed(speeder);
            p.attackSpeedAdder += speeder;
            p.AddAttributeSpeed(speeder);
            restSpeed[pt] = rem - speeder;
        }
    }
}
