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

public class Synergy_极致之冰 : BaseSynergyData
{
    private int freezeLevel;
    private float realDamage;

    public Synergy_极致之冰()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 3, Value = 10f, Value2 = 1f, Description = "羁绊队员造成伤害时，为僵尸附加10点冻结值，僵尸被冻结时额外造成100%伤害" },
            new SynergyLevelData { ActiveCount = 5, Value = 20f, Value2 = 1.5f, Description = "20冻结值，150%伤害" },
            new SynergyLevelData { ActiveCount = 7, Value = 50f, Value2 = 2f, Description = "50冻结值，200%伤害" },
            new SynergyLevelData { ActiveCount = 10, Value = 100f, Value2 = 3f, Description = "100冻结值，300%伤害" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)15;
    }
    public override void OnBoardStart(Board board)
    {
        var d = GetData();
        if (d == null) return;
        freezeLevel = (int)d.Value;
        realDamage = d.Value2;
        ListenOnZombieTakeDamage(OnZombieTakeDamage);
    }
    private void OnZombieTakeDamage(DamageInfo info)
    {
        if (info.zombie == null || plantsContained == null || !plantsContained.Contains(info.thePlantType))
            return;
        info.zombie.AddfreezeLevel(freezeLevel);
        if (info.zombie.freezeSpeed == 0f)
            info.zombie.ApplyDamage(DamageType.Normal, (int)(info.damage * realDamage), (PlantType)(-1));
    }
}
