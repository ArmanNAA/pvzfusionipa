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
using Game.Damage;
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

public class Synergy_烈焰战士 : BaseSynergyData
{
    // The shared calculator has built-in slots 0 through 6.
    private const CalculatorType HeatSynergyCalculator = (CalculatorType)7;
    private const double BaseHeatMultiplier = 1.5d;

    public Synergy_烈焰战士()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 3, Value = 0.1f, Value2 = 0.4f, Description = "羁绊队员获得10%独立伤害增幅，红温伤害增幅提高40%" },
            new SynergyLevelData { ActiveCount = 5, Value = 0.2f, Value2 = 0.8f, Description = "20%独立伤害增幅，80%伤害增幅" },
            new SynergyLevelData { ActiveCount = 7, Value = 0.3f, Value2 = 1.2f, Description = "30%独立伤害增幅，120%伤害增幅" },
            new SynergyLevelData { ActiveCount = 9, Value = 0.5f, Value2 = 2f, Description = "50%独立伤害增幅，200%伤害增幅" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)17;
    }
    public override void OnBoardStart(Board board)
    {
        var d = GetData();
        ApplyBoardDamage(board, d?.Value ?? 0f, d?.Value2);
        if (GetBoardHeatBonus(board) == 0f) return;

        void AttachHeatCalculator(Zombie zombie)
        {
            if (zombie == null || zombie.board != board) return;
            zombie.EnsureDamageCalculator().Add(HeatSynergyCalculator, new HeatDamageCalculator(this, zombie));
        }

        foreach (var zombie in Lawnf.GetAllZombies(board)) AttachHeatCalculator(zombie);
        ListenWithData(GameEvent.OnZombieSpawn, value => AttachHeatCalculator(value as Zombie));
    }

    private sealed class HeatDamageCalculator : IDamageCalculator
    {
        private readonly Synergy_烈焰战士 synergy;
        private readonly Zombie target;

        internal HeatDamageCalculator(Synergy_烈焰战士 synergy, Zombie target)
        {
            this.synergy = synergy;
            this.target = target;
        }

        public void ApplyDamage(ref DamageContext context)
        {
            if (context.fix || target == null || !target.isJalaed || target.board != Board.Instance) return;
            float bonus = synergy.GetBoardHeatBonus(target.board);
            if (bonus == 0f) return;
            // TakeDamageCore applies the baseline 1.5x after this calculator.
            context.damage *= (BaseHeatMultiplier + bonus) / BaseHeatMultiplier;
        }
    }
}
