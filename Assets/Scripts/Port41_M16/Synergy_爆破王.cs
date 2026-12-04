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

public class Synergy_爆破王 : BaseSynergyData
{
    private float damage;
    private float time;
    private Vector2 shootPos;
    private float cool;

    public Synergy_爆破王()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 2, Value = 1f, Value2 = 0.8f, Description = "羁绊队员造成伤害时，在每行发射一枚爆炸樱桃，伤害为本次伤害的100%，冷却0.8秒" },
            new SynergyLevelData { ActiveCount = 4, Value = 2f, Value2 = 0.5f, Description = "200%伤害，冷却0.5秒" },
            new SynergyLevelData { ActiveCount = 6, Value = 3f, Value2 = 0.3f, Description = "300%伤害，冷却0.3秒" },
            new SynergyLevelData { ActiveCount = 10, Value = 8f, Value2 = 0.1f, Description = "800%伤害，冷却0.1秒" },
            new SynergyLevelData { ActiveCount = 14, Value = 15f, Value2 = 0.05f, Description = "1500%伤害，冷却0.05秒" },
            new SynergyLevelData { ActiveCount = 19, Value = 100f, Value2 = 0.01f, Description = "10000%伤害，冷却0.01秒" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)9;
    }
    public override void OnBoardStart(Board board)
    {
        var d = GetData();
        shootPos.x = Lawnf.GetBoxXFromColumn(0);
        if (d == null) return;
        damage = d.Value;
        cool = d.Value2;
        time = 0f;
        ListenOnZombieTakeDamage(info => OnZombieTakeDamage(board, info));
    }
    private void OnZombieTakeDamage(Board board, DamageInfo damageInfo)
    {
        if (board == null || board != Board.Instance || damageInfo.zombie == null || damageInfo.zombie.board != board ||
            plantsContained == null || !plantsContained.Contains(damageInfo.thePlantType) ||
            Time.time - time <= cool || !board.TryGetComponent<CreateBullet>(out var spawner))
            return;
        time = Time.time;
        for (int r = 0; r < board.roadNum; r++)
        {
            shootPos.y = (Mouse.Instance != null ? Mouse.Instance.GetLandY(shootPos.x, r) : 1.5f - r * 1.4f) + 0.6f;
            var go = spawner.SetBullet(shootPos.x, shootPos.y, r, 3, 0);
            if (go != null && go.TryGetComponent<Bullet>(out var bul))
            {
                bul.Damage = Mathf.RoundToInt(damageInfo.damage * damage);
                bul.fromType = (PlantType)264;
            }
        }
    }
}
