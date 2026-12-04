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

public class Synergy_蘑菇岛 : BaseSynergyData
{
    private Board activeBoard;
    private int count;
    private float damageMultiplier;
    private TravelMgr luckOwner;
    private float luckModifier;

    public Synergy_蘑菇岛()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 2, Value = 0.6f, Description = "我方小队获得12%幸运一击率，我方每造成2000次伤害，对全场僵尸造成一次60%的基础伤害" },
            new SynergyLevelData { ActiveCount = 4, Value = 0.12f, Description = "24%幸运一击率，120%基础伤害" },
            new SynergyLevelData { ActiveCount = 6, Value = 0.18f, Description = "36%幸运一击率，180%基础伤害" },
            new SynergyLevelData { ActiveCount = 8, Value = 0.24f, Description = "48%幸运一击率，240%基础伤害" },
            new SynergyLevelData { ActiveCount = 11, Value = 0.6f, Description = "60%幸运一击率，600%基础伤害" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)2;
    }
    public override void OnBoardStart(Board board)
    {
        RemoveLuckModifier();
        var d = GetData();
        var manager = TravelMgr.Instance;
        if (d == null || board == null || Board.Instance != board || manager == null) return;
        activeBoard = board;
        luckOwner = manager;
        luckModifier = d.Value;
        manager.luckyStrike += luckModifier;
        count = 0;
        damageMultiplier = d.ActiveCount == 12 ? 12f : d.Value * 100f * 0.1f;
        ListenOnZombieTakeDamage(OnZombieTakeDamage);
    }
    public override void OnBoardEnd(Board board)
    {
        if (ReferenceEquals(activeBoard, board)) RemoveLuckModifier();
        base.OnBoardEnd(board);
    }

    public override void EndRuntime()
    {
        RemoveLuckModifier();
        base.EndRuntime();
    }

    private void RemoveLuckModifier()
    {
        if (luckOwner != null) luckOwner.luckyStrike -= luckModifier;
        luckOwner = null;
        luckModifier = 0f;
        activeBoard = null;
    }

    public void OnZombieTakeDamage(DamageInfo obj)
    {
        var board = activeBoard;
        if (board == null || board != Board.Instance || obj.zombie == null || obj.zombie.board != board)
            return;
        count++;
        if (count < 2000) return;
        count = 0;
        int basic = TravelMgr.Instance != null ? TravelMgr.Instance.BasicDamage : 20;
        int dmg = (int)(basic * damageMultiplier);
        board.StartCoroutine(ReleaseDamage(board, dmg));
    }

    private IEnumerator ReleaseDamage(Board board, int damage)
    {
        do
        {
            yield return null;
            if (board == null || board != activeBoard || board != Board.Instance) yield break;
        }
        while (GameAPP.theGameStatus != 0);

        foreach (var zombie in Lawnf.GetAllZombies(board))
        {
            if (board != activeBoard || board != Board.Instance) yield break;
            if (zombie != null && zombie.board == board && zombie.theStatus != 1 && !zombie.isMindControlled)
                zombie.TakeSourcedDamage(DamageType.Normal, damage, PlantType.Synergy_蘑菇岛);
        }
    }
}
