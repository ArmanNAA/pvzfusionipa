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

public class BoardSpawner
{
    public Board board;
    private int theWave;
    private readonly Dictionary<int, int> rowsSpawns = new Dictionary<int, int>();
    private readonly Dictionary<int, int> mowerSpawns = new Dictionary<int, int>();

    public BoardSpawner(Board board)
    {
        this.board = board;
    }
    private void AdjustRowForSpecialZombies(ref ZombieType zombieType, ref int row)
    {
        if ((int)zombieType == 18 && board != null && board.iceRoadX != null && row >= 0 && row < board.iceRoadX.Length)
        {
            if (Mathf.Approximately(board.iceRoadX[row], board.ClearedIceRoadX))
                zombieType = (ZombieType)16;
        }
        int zId = (int)zombieType;
        if (zId == 236 || zId == 244)
        {
            row = board != null ? Mathf.Max(0, board.roadNum / 2) : 2;
            return;
        }
        if ((zId == 26 || zId == 53 || zId == 205 || zId == 245 || (zId >= 327 && zId <= 329)) && row == 0 && board != null && board.roadNum > 1 && !board.boardTag.isHugeGravity)
        {
            row = UnityEngine.Random.Range(1, board.roadNum);
        }
        if ((zId == 212 || zId == 221 || zId == 233 || zId == 241 || (zId >= 35 && zId <= 43)) && IsRowProtected(row))
        {
            var unp = GetUnprotectedRows();
            if (unp != null && unp.Count > 0)
                row = unp[UnityEngine.Random.Range(0, unp.Count)];
        }
    }
    private ZombieType AdjustZombieForTerrain(ZombieType originalType, ref int targetRow)
    {
        if (board == null || board.roadType == null || targetRow < 0 || targetRow >= board.roadType.Length)
            return originalType;
        int terrain = board.roadType[targetRow];
        if (terrain == 1)
            return HandleWaterTerrain(originalType, ref targetRow);
        if (terrain == 5)
            return HandleRiverTerrain(originalType, ref targetRow);
        if (terrain == 7)
        {
            targetRow = GetRandomLandRow();
            return originalType;
        }
        return HandleLandTerrain(originalType, ref targetRow);
    }
    private void ApplyGameModeEffects(Zombie zombie, int spawnIndex)
    {
        if (zombie == null || board == null) return;
        if (board.boardTag.playerShooting && spawnIndex == 0 && (theWave % 30) == 0)
        {
            zombie.SetGold();
            zombie.transform.localScale *= 2f;
            Lawnf.SetZombieHealth(zombie, 5f);
            if (PlayerShootingManager.Instance?.player != null && PlayerShootingManager.Instance.player.GetBuffCount((PlayerBuff)17) > 0)
                board.GetMoney(300f, false);
        }
    }
    private void ApplyZombieTypeSpecificEffects(Zombie zombie)
    {
        if (zombie == null || board == null) return;
        if (zombie.theZombieType == 45 && board.boardTag.bungiBattle && UnityEngine.Random.Range(0, 10) != 1 && zombie is global::BungiZombie bz)
        {
            bz.SetZombie();
        }
    }
    private void AwardPointsForTravelZombie(Zombie zombie)
    {
        if (zombie == null || board == null) return;
        float pts = Mathf.Min(1.5f, zombie.TotalAllHealth / 10000f);
        board.GetPoint(pts, true);
    }
    private List<int> GetAvaliableRows()
    {
        var rows = new List<int>();
        int n = board != null ? Mathf.Max(1, board.roadNum) : 5;
        for (int i = 0; i < n; i++)
            if (board == null || board.disAllowSetZombie == null || i >= board.disAllowSetZombie.Length || !board.disAllowSetZombie[i])
                rows.Add(i);
        if (rows.Count == 0) rows.Add(0);
        return rows;
    }
    public int GetRandomLandRow()
    {
        var land = new List<int>();
        foreach (int r in GetAvaliableRows())
            if (board == null || board.roadType == null || r >= board.roadType.Length || (board.roadType[r] != 1 && board.roadType[r] != 5 && board.roadType[r] != 7))
                land.Add(r);
        if (land.Count > 0) return land[UnityEngine.Random.Range(0, land.Count)];
        return GetRandomRow();
    }
    public int GetRandomRow()
    {
        var rows = GetAvaliableRows();
        return rows[UnityEngine.Random.Range(0, rows.Count)];
    }
    private int GetRandomWaterRow()
    {
        var water = new List<int>();
        foreach (int r in GetAvaliableRows())
            if (board != null && board.roadType != null && r < board.roadType.Length && board.roadType[r] == 1)
                water.Add(r);
        if (water.Count > 0) return water[UnityEngine.Random.Range(0, water.Count)];
        return GetRandomRow();
    }
    private int GetRowWithMinSpawns(List<int> availableRows)
    {
        if (availableRows == null || availableRows.Count == 0) return 0;
        int bestCount = int.MaxValue;
        foreach (int r in availableRows)
        {
            int c = rowsSpawns.TryGetValue(r, out var cur) ? cur : 0;
            if (c < bestCount) bestCount = c;
        }
        var tied = new List<int>();
        foreach (int r in availableRows)
        {
            int c = rowsSpawns.TryGetValue(r, out var cur) ? cur : 0;
            if (c == bestCount) tied.Add(r);
        }
        return tied[UnityEngine.Random.Range(0, tied.Count)];
    }
    private List<int> GetUnprotectedRows()
    {
        var res = new List<int>();
        foreach (int r in GetAvaliableRows())
            if (!IsRowProtected(r)) res.Add(r);
        return res;
    }
    private ZombieType HandleLandTerrain(ZombieType zombieType, ref int row)
    {
        int id = (int)zombieType;
        bool isPureWater = (TypeMgr.WaterZombie(zombieType) || id == 14 || id == 17 || id == 19 || id == 200)
            && !TypeMgr.AmphibiousZombieToLand.ContainsKey(id)
            && !TypeMgr.AmphibiousZombieToWater.ContainsValue(id);
        if (isPureWater)
        {
            var waterRows = new List<int>();
            foreach (int r in GetAvaliableRows())
                if (board != null && board.roadType != null && r < board.roadType.Length && board.roadType[r] == 1)
                    waterRows.Add(r);
            row = waterRows.Count > 0 ? GetRowWithMinSpawns(waterRows) : -1;
        }
        return zombieType;
    }
    private ZombieType HandleRiverTerrain(ZombieType zombieType, ref int row)
    {
        if (!TypeMgr.IsDriverZombie(zombieType))
            return CreateZombie.GetDuckZombie(zombieType);
        row = GetRandomLandRow();
        return zombieType;
    }
    private ZombieType HandleWaterTerrain(ZombieType zombieType, ref int row)
    {
        bool canSwim = TypeMgr.WaterZombie(zombieType)
            || TypeMgr.IsAirZombie(zombieType)
            || TypeMgr.AmphibiousZombieToWater.ContainsKey((int)zombieType)
            || TypeMgr.AmphibiousZombieToLand.ContainsKey((int)zombieType)
            || CreateZombie.CanSpawnOnWater((int)zombieType);
        if (!canSwim)
            row = GetRandomLandRow();
        return zombieType;
    }
    private bool IsRowProtected(int row)
    {
        if (mowerSpawns.TryGetValue(row, out var protectedWave))
            return (theWave - protectedWave) <= 2;
        return false;
    }
    public void MowerStart(int row, int wave)
    {
        mowerSpawns[row] = wave;
    }
    public void ResetMowerProtection()
    {
        mowerSpawns.Clear();
    }
    public void SummonZombies(int wave)
    {
        if (board == null || CreateZombie.Instance == null) return;
        theWave = wave;
        board.zombieTotalHealth = 0f;
        board.boardEntity ??= new BoardEntity();
        if (!board.boardEntity.waveZombies.ContainsKey(wave))
            board.boardEntity.waveZombies[wave] = new List<Zombie>();

        var expired = new List<int>();
        foreach (var kv in mowerSpawns)
            if (kv.Value > wave || (wave - kv.Value) > 2) expired.Add(kv.Key);
        foreach (int k in expired) mowerSpawns.Remove(k);
        rowsSpawns.Clear();

        if (InitZombieList.zombieList == null) return;
        int slots = InitZombieList.zombieList.GetLength(0);
        int waveCols = InitZombieList.zombieList.GetLength(1);
        if (wave < 0 || wave >= waveCols) return;

        float waveProgressHealth = 0f;
        for (int i = 0; i < slots; i++)
        {
            int rawId = InitZombieList.zombieList[i, wave];
            if (rawId < 0) continue;
            var zType = (ZombieType)rawId;
            int row = GetRandomRow();
            if (wave < board.roadNum && i < board.roadNum)
                row = GetRowWithMinSpawns(GetAvaliableRows());
            zType = AdjustZombieForTerrain(zType, ref row);
            if (row < 0) continue;
            AdjustRowForSpecialZombies(ref zType, ref row);
            if (row < 0) continue;

            GameObject go = (int)zType == 45
                ? board.SpawnWaveZombie(45, row)
                : CreateZombie.Instance.SetZombie(0, row, (int)zType, 0f, false);
            if (go == null || !go.TryGetComponent<Zombie>(out var z)) continue;
            rowsSpawns[row] = (rowsSpawns.TryGetValue(row, out var cur) ? cur : 0) + 1;

            ApplyGameModeEffects(z, i);
            if (board.isEndless || board.boardTag.ultimateEndless)
                board.SetHealthInTravel(z);
            if (board.isEndless)
                AwardPointsForTravelZombie(z);
            ApplyZombieTypeSpecificEffects(z);
            if (wave > 0 && (wave % 10) == 0)
                board.OnNaturalGoldLeader(z);
            if (z.theZombieType != 45 || !board.boardTag.bungiBattle)
                board.boardEntity.AddWaveZombie(wave, z);
            if (board.IsMaLiangBoard)
            {
                board.zombieTotalHealth += z.theHealth + z.theFirstArmorHealth + z.theSecondArmorHealth * .2f;
                board.zombieSpawnHealth = (wave + 1) % 10 == 0 ? 0f : board.zombieTotalHealth * UnityEngine.Random.Range(.4f, .65f);
                continue;
            }
            board.zombieTotalHealth += (int)z.theHealth + z.theFirstArmorHealth + z.theSecondArmorHealth;
            waveProgressHealth += z.CurrentFirstHealth + z.theFirstArmorHealth * 0.2f;
            if (!board.isEndless && (wave + 1) % 10 != 0)
                board.zombieCurrentWaveHealth = waveProgressHealth * UnityEngine.Random.Range(0.4f, 0.65f);
            else if (board.isEndless)
                board.zombieCurrentWaveHealth = waveProgressHealth * 0.35f;
            else
                board.zombieCurrentWaveHealth = 0f;
            if (board.boardTag.bungiBattle)
            {
                board.zombieSpawnHealth = 1f;
                board.zombieCurrentWaveHealth = 0f;
            }
        }
        if (board.IsMaLiangBoard) board.zombieCurrentWaveHealth += board.zombieTotalHealth;
        board.zombieCurrentHealth += board.zombieTotalHealth;
    }
}
