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

public class Synergy_召唤师 : BaseSynergyData
{
    private float damage;
    private float x;

    public Synergy_召唤师()
    {
    }
    public override List<SynergyLevelData> GetAllData()
    {
        return new List<SynergyLevelData>
        {
            new SynergyLevelData { ActiveCount = 2, Value = 2f, Description = "魅惑僵尸死亡时，在本行发射一个200%基础伤害的超级魅惑子弹" },
            new SynergyLevelData { ActiveCount = 4, Value = 8f, Description = "500%基础伤害" },
        };
    }
    public override SynergyType GetSynergyType()
    {
        return (SynergyType)18;
    }
    public override void OnBoardStart(Board board)
    {
        var d = GetData();
        if (d == null) return;
        damage = d.Value;
        x = Lawnf.GetBoxXFromColumn(0);
        ListenWithData(GameEvent.ZombieDeath, obj => OnZombieDeath(board, obj));
    }
    private void OnZombieDeath(Board board, object obj)
    {
        if (board == null || board != Board.Instance || !(obj is Zombie z) || z == null ||
            z.board != board || !z.isMindControlled || !board.TryGetComponent<CreateBullet>(out var spawner))
            return;
        float y = (Mouse.Instance != null ? Mouse.Instance.GetLandY(x, z.theZombieRow) : z.transform.position.y) + 0.6f;
        var go = spawner.SetBullet(x, y, z.theZombieRow, 14, 0);
        if (go != null && go.TryGetComponent<Bullet>(out var bul))
        {
            int basic = TravelMgr.Instance != null ? TravelMgr.Instance.BasicDamage : 20;
            bul.Damage = Mathf.RoundToInt(basic * damage);
            bul.fromType = (PlantType)267;
        }
    }
}
