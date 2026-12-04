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

public class LavaEnvironment : IBoardEnvironment
{
    private float lavaTimer;
    private float explodeTimer;
    private readonly Board board;
    private readonly List<BoardGrid> lavaGrid = new List<BoardGrid>();
    private readonly HashSet<int> lavaRows;
    private BoardGrid explodeGrid;
    private LayerMask zombieLayer;
    private Coroutine explodeCoroutine;
    private readonly int normalDamage;
    private readonly int explodeDamage;

    public LavaEnvironment(Board board)
    {
        this.board = board;
        this.lavaRows = new HashSet<int>();
        this.normalDamage = 20;
        this.explodeDamage = 500;
        this.zombieLayer = LayerMask.GetMask("Zombie");
        if (board != null)
        {
            var gs = board.EnsureGridSystem();
            int cols = board.columnNum;
            int rows = board.roadNum;
            for (int r = 0; r < rows; r++)
            {
                if (board.roadType != null && r < board.roadType.Length && board.roadType[r] == 2)
                {
                    lavaRows.Add(r);
                    for (int c = 0; c < cols; c++)
                    {
                        var g = gs?.GetGrid(c, r);
                        if (g != null) lavaGrid.Add(g);
                    }
                }
            }
        }
    }
    private bool CheckPlant(Plant plant)
    {
        return plant != null && plant.thePlantHealth > 0 && !plant.isAshy && !TypeMgr.IsWaterPlant(plant.thePlantType);
    }
    private bool CheckZombie(Zombie zombie)
    {
        return zombie != null && zombie.theStatus != 1 && !TypeMgr.WaterZombie((ZombieType)zombie.theZombieType);
    }
    private void DamageUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        lavaTimer += Time.deltaTime;
        if (lavaTimer < 1f) return;
        lavaTimer = 0f;
        int dmg = Mathf.Max(10, normalDamage);
        for (int i = 0; i < lavaGrid.Count; i++)
        {
            var grid = lavaGrid[i];
            if (grid == null || grid.plants == null) continue;
            for (int pIdx = grid.plants.Count - 1; pIdx >= 0; pIdx--)
            {
                var p = grid.plants[pIdx];
                if (CheckPlant(p))
                {
                    p.TakeDamage(dmg);
                    p.FlashOnce();
                }
            }
        }
        foreach (int r in lavaRows)
        {
            foreach (var z in Lawnf.GetZombiesByRow(r))
            {
                if (CheckZombie(z)) z.TakeDamage(1, dmg);
            }
        }
    }
    private void ExplodeUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0 || lavaGrid.Count == 0) return;
        explodeTimer += Time.deltaTime;
        if (explodeTimer >= 12f && explodeCoroutine == null)
        {
            explodeTimer = 0f;
            explodeCoroutine = board.StartCoroutine(LavaExplode());
        }
    }
    private IEnumerator LavaExplode()
    {
        if (lavaGrid.Count > 0)
        {
            explodeGrid = lavaGrid[UnityEngine.Random.Range(0, lavaGrid.Count)];
            if (explodeGrid != null && Mouse.Instance != null)
            {
                Vector2 pos = new Vector2(Mouse.Instance.GetBoxXFromColumn(explodeGrid.theColumn), Mouse.Instance.GetBoxYFromRow(explodeGrid.theRow));
                CreateParticle.SetParticle((int)ParticleType.Fire, pos, explodeGrid.theRow);
                yield return new WaitForSeconds(1f);
                foreach (var p in Lawnf.Get1x1Plants(explodeGrid.theColumn, explodeGrid.theRow))
                    if (CheckPlant(p)) p.TakeDamage(Mathf.Max(200, explodeDamage));
                foreach (var z in Lawnf.GetZombiesByRow(explodeGrid.theRow))
                    if (CheckZombie(z) && Mathf.Abs(z.transform.position.x - pos.x) <= 1.2f)
                        z.TakeDamage(1, Mathf.Max(200, explodeDamage));
            }
        }
        explodeCoroutine = null;
    }
    public virtual void OnFire(int row)
    {
        lavaRows?.Add(row);
    }
    public virtual void OnFreeze()
    {
        if (board != null && explodeCoroutine != null)
        {
            board.StopCoroutine(explodeCoroutine);
            explodeCoroutine = null;
        }
        explodeTimer = 0f;
    }
    public virtual void OnUpdate()
    {
        DamageUpdate();
        ExplodeUpdate();
    }
}
