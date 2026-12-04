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

public class Synergy_后院守卫 : BaseSynergyData
{
    private Board activeBoard;
    private int count;
    private int maxCount;
    private float damageMultiplier;

    public Synergy_后院守卫()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 2, Value = 1f, Value2 = 600f, Description = "我方每击杀600只僵尸，释放全屏火焰，造成100%的基础伤害" },
            new SynergyLevelData { ActiveCount = 4, Value = 3f, Value2 = 500f, Description = "500击杀，300%基础伤害" },
            new SynergyLevelData { ActiveCount = 6, Value = 6f, Value2 = 400f, Description = "400击杀，600%基础伤害" },
            new SynergyLevelData { ActiveCount = 8, Value = 9f, Value2 = 300f, Description = "300击杀，900%基础伤害" },
            new SynergyLevelData { ActiveCount = 11, Value = 12f, Value2 = 200f, Description = "200击杀，1200%基础伤害" },
            new SynergyLevelData { ActiveCount = 14, Value = 20f, Value2 = 100f, Description = "100击杀，2000%基础伤害" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)3;
    }
    public override void OnBoardStart(Board board)
    {
        var d = GetData();
        count = 0;
        activeBoard = d != null ? board : null;
        if (activeBoard == null) return;
        maxCount = Mathf.Max(1, (int)d.Value2);
        damageMultiplier = d.Value;
        ListenWithData(GameEvent.ZombieDeath, OnZombieDeath);
    }
    public override void OnBoardEnd(Board board)
    {
        if (ReferenceEquals(activeBoard, board)) activeBoard = null;
    }

    public void OnZombieDeath(object obj)
    {
        var board = activeBoard;
        if (board == null || board != Board.Instance || !(obj is Zombie zombie) || zombie == null || zombie.board != board)
            return;
        count++;
        if (count < maxCount) return;
        count = 0;
        int basic = TravelMgr.Instance != null ? TravelMgr.Instance.BasicDamage : 20;
        int dmg = Mathf.RoundToInt(basic * damageMultiplier);
        board.StartCoroutine(ReleaseFireLines(board, dmg));
    }

    private IEnumerator ReleaseFireLines(Board board, int damage)
    {
        do
        {
            yield return null;
            if (board == null || board != activeBoard || board != Board.Instance) yield break;
        }
        while (GameAPP.theGameStatus != 0);

        for (int row = 0; row < board.roadNum; row++)
        {
            if (board != activeBoard || board != Board.Instance) yield break;
            board.boardAction.CreateFireLine(row, damage, false, false, true, null, 262);
        }
    }
}
