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

public class Synergy_磁力科技 : BaseSynergyData
{
    private int energy;
    private float damage;

    public Synergy_磁力科技()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 2, Value = 0.8f, Description = "羁绊队员命中僵尸时，为究极流星充能，充能满时流星落下造成80%基础伤害" },
            new SynergyLevelData { ActiveCount = 4, Value = 1.6f, Description = "160%基础伤害" },
            new SynergyLevelData { ActiveCount = 6, Value = 2.4f, Description = "240%基础伤害" },
            new SynergyLevelData { ActiveCount = 8, Value = 4f, Description = "400%基础伤害" },
            new SynergyLevelData { ActiveCount = 10, Value = 8f, Description = "800%基础伤害" },
            new SynergyLevelData { ActiveCount = 12, Value = 16f, Description = "1600%基础伤害" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)10;
    }
    public override void OnBoardStart(Board board)
    {
        energy = 0;
        var d = GetData();
        if (board == null || d == null || TravelMgr.Instance == null) return;
        damage = TravelMgr.Instance.BasicDamage * d.Value;
        ListenOnZombieTakeDamage(info => OnZombieTakeDamage(board, info));
    }
    private void OnZombieTakeDamage(Board board, DamageInfo info)
    {
        if (board == null || board != Board.Instance || info.zombie == null || info.zombie.board != board ||
            plantsContained == null || !plantsContained.Contains(info.thePlantType))
            return;
        energy++;
        if (energy < 1000) return;
        energy -= 1000;
        int dmg = (int)damage;
        var prefab = GameAPP.particlePrefab[12];
        if (prefab != null)
        {
            var go = UnityEngine.Object.Instantiate(prefab, board.transform);
            if (go != null && go.TryGetComponent<BigStar>(out var star))
            {
                star.baseDamage = dmg;
                star.fromType = (PlantType)265;
            }
        }
        else
        {
            foreach (var z in Lawnf.GetAllZombies(board))
                if (z != null && z.theStatus != 1) z.ApplyDamage(DamageType.Normal, dmg, (PlantType)265);
        }
    }
}
