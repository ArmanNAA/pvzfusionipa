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

public class Synergy_寰宇 : BaseSynergyData
{
    private Coroutine coroutine;

    public Synergy_寰宇()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 2, Value = 1f, Value2 = 0.4f, Description = "每30秒召唤流星造成100%基础伤害，并为植物增加40%攻击力，羁绊队员获得双倍，最多叠加1层" },
            new SynergyLevelData { ActiveCount = 3, Value = 2f, Value2 = 0.6f, Description = "200%基础伤害，60%攻击力，2层" },
            new SynergyLevelData { ActiveCount = 5, Value = 4f, Value2 = 0.8f, Description = "400%基础伤害，80%攻击力，3层" },
            new SynergyLevelData { ActiveCount = 7, Value = 8f, Value2 = 1.2f, Description = "800%基础伤害，120%攻击力，4层" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)7;
    }
    public override void OnBoardEnd(Board board)
    {
        if (coroutine != null && board != null)
            board.StopCoroutine(coroutine);
        coroutine = null;
    }
    public override void OnBoardStart(Board board)
    {
        if (coroutine != null && board != null)
            board.StopCoroutine(coroutine);
        coroutine = null;
        var d = GetData();
        if (d == null || board == null) return;
        int addCount = d.ActiveCount / 2;
        coroutine = board.StartCoroutine(Star(d.Value, d.Value2, addCount));
    }
    private IEnumerator Star(float starDamage, float plantDamage, int addCount)
    {
        float timer = 30f;
        int stacks = 0;
        while (true)
        {
            yield return null;
            if (GameAPP.theGameStatus != 0) continue;
            timer -= Time.deltaTime;
            if (timer > 0f) continue;

            timer = 30f;
            if (stacks < addCount) stacks++;
            var travel = TravelMgr.Instance;
            var b = Board.Instance;
            if (travel == null || b == null) continue;
            int dmg = (int)(travel.BasicDamage * starDamage);
            GameObject meteor = GameAPP.particlePrefab?[10];
            if (meteor != null)
            {
                var go = UnityEngine.Object.Instantiate(meteor, b.transform);
                if (go != null && go.TryGetComponent<BigStar>(out var star))
                {
                    star.baseDamage = dmg;
                    star.fromType = (PlantType)263;
                }
            }

            foreach (var p in Lawnf.GetAllPlants(b))
            {
                if (p == null) continue;
                bool member = plantsContained != null && plantsContained.Contains((PlantType)p.thePlantType);
                float mult = member ? plantDamage * stacks * 2f : plantDamage * stacks;
                p.ModifyDamage(PlantDamageAdder.Synergy_寰宇, mult);
            }
        }
    }
}
