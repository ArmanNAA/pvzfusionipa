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

public class Synergy_持续伤害 : BaseSynergyData
{
    private Board activeBoard;
    private Coroutine coroutine;

    public Synergy_持续伤害()
    {
    }
    public IEnumerator DamageZombies(float damage) => DamageZombies(Board.Instance, damage);

    private IEnumerator DamageZombies(Board board, float damage)
    {
        float timer = 1f;
        while (true)
        {
            yield return null;
            if (board == null || board != Board.Instance) yield break;
            if (GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame) continue;
            timer -= Time.deltaTime;
            if (timer > 0f) continue;
            timer = 1f;
            foreach (var z in Lawnf.GetAllZombies(board))
            {
                if (board != Board.Instance) yield break;
                if (z == null || z.board != board || z.theStatus == 1 || z.isMindControlled) continue;
                int buffCount = 0;
                if (z.HasBuff(EffectType.Jala)) buffCount++;
                if (z.HasBuff(EffectType.Cold)) buffCount++;
                if (z.HasBuff(EffectType.Ember)) buffCount++;
                if (z.HasBuff(EffectType.Poison)) buffCount++;
                if (buffCount > 0)
                    z.TakeSourcedDamage(DamageType.NormalAll, (int)(buffCount * damage), PlantType.Synergy_持续伤害);
            }
        }
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 2, Value = 0.5f, Description = "羁绊队员获得20%独立伤害增幅，僵尸每有一种状态异常，每秒受到50%基础伤害" },
            new SynergyLevelData { ActiveCount = 3, Value = 1f, Description = "40%独立伤害增幅，100%基础伤害" },
            new SynergyLevelData { ActiveCount = 5, Value = 2f, Description = "100%独立伤害增幅，200%基础伤害" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)16;
    }
    public override void OnBoardEnd(Board board)
    {
        if (ReferenceEquals(activeBoard, board)) StopDamage();
        base.OnBoardEnd(board);
    }

    public override void EndRuntime()
    {
        StopDamage();
        base.EndRuntime();
    }

    private void StopDamage()
    {
        if (coroutine != null && activeBoard != null)
            activeBoard.StopCoroutine(coroutine);
        coroutine = null;
        activeBoard = null;
    }

    public override void OnBoardStart(Board board)
    {
        StopDamage();
        var d = GetData();
        ApplyBoardDamage(board, d?.Value ?? 0f);
        if (d == null || board == null || Board.Instance != board) return;
        int basic = TravelMgr.Instance != null ? TravelMgr.Instance.BasicDamage : 20;
        float dotDamage = d.Value * 0.5f * basic;
        activeBoard = board;
        coroutine = board.StartCoroutine(DamageZombies(board, dotDamage));
    }
}
