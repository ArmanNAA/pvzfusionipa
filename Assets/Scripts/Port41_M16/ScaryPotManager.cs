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

public class ScaryPotManager
{
    private static readonly HashSet<int> ExcludedZombieIds = new HashSet<int>
    {
        211, 212, 41, 42, 44, 46, 54, 60, 65, 247
    };

    public ScaryPotManager() { }

    public static void CreateScaryPot(PlantType thePlantType, int theColumn, int theRow, GridItemType potType = GridItemType.ScaryPot)
    {
        var pot = SpawnPot(theColumn, theRow, potType);
        if (pot != null)
        {
            pot.thePlantType = (int)thePlantType;
            pot.theZombieType = -1;
        }
    }

    public static void CreateScaryPot(ZombieType theZombieType, int theColumn, int theRow, GridItemType potType = GridItemType.ScaryPot)
    {
        var pot = SpawnPot(theColumn, theRow, potType);
        if (pot != null)
        {
            pot.thePlantType = -1;
            pot.theZombieType = (int)theZombieType;
        }
    }

    private static ScaryPot SpawnPot(int column, int row, GridItemType type)
    {
        if (!(GridItem.Spawn(column, row, (int)type) is ScaryPot pot)) return null;
        int layer = SortingLayer.NameToID($"plant{pot.board.VisualRow(row)}");
        foreach (var renderer in pot.GetComponentsInChildren<SpriteRenderer>(true))
            if (renderer.sortingLayerID == 0) renderer.sortingLayerID = layer;
        return pot;
    }

    private static Queue<T> GetShuffledTypes<T>(List<T> pool)
    {
        var remaining = pool == null ? new List<T>() : new List<T>(pool);
        var result = new Queue<T>(remaining.Count);
        while (remaining.Count > 0)
        {
            int index = UnityEngine.Random.Range(0, remaining.Count);
            result.Enqueue(remaining[index]);
            remaining.RemoveAt(index);
        }
        return result;
    }

    public static ZombieType GetRandomZombieType()
    {
        var pool = new List<ZombieType>();
        bool pvp = Board.Instance != null && Board.Instance.boardTag.pvpScaryPot;
        foreach (ZombieType zt in Enum.GetValues(typeof(ZombieType)))
        {
            int id = (int)zt;
            if (id < 0 || ExcludedZombieIds.Contains(id) || GameAPP.zombiePrefab[id] == null) continue;
            if (TypeMgr.UltiZombie_level(zt)) continue;
            if (pvp && ((TypeMgr.WaterZombie(zt) && !TypeConfiguration.ToLand.ContainsKey(id))
                || (GameAPP.bannedInPVPScaryPot_zombie != null && GameAPP.bannedInPVPScaryPot_zombie.Contains(zt)))) continue;
            pool.Add(zt);
        }
        if (pool.Count == 0) return ZombieType.NormalZombie;
        return pool[UnityEngine.Random.Range(0, pool.Count)];
    }

    internal static List<PlantType> GetRandomCardPool()
    {
        var pool = new List<PlantType>();
        foreach (int id in GameAPP.plantPrefab.GetRegisteredIds())
        {
            if (TypeMgr.IsWaterPlant(id) || TypeMgr.FlyingPlants(id) || TypeMgr.IsPot(id) || TypeMgr.IsPumpkin(id))
                continue;
            if ((id >= 350 && id < 500) || (id >= 244 && id <= 247)
                || id == 219 || id == 227 || id == 233 || id == 250 || id == 256 || id == 1169)
                continue;
            if (GameAPP.plantPrefab[id] != null)
                pool.Add((PlantType)id);
        }
        return pool;
    }

    internal static bool TryCreateLeaderPot(int column, int row)
    {
        var leaders = TypeMgr.LeaderZombies.Where(type => GameAPP.zombiePrefab[(int)type] != null).ToList();
        if (leaders.Count == 0) return false;
        var pot = SpawnPot(column, row, GridItemType.ScaryPot_red);
        if (pot == null) return false;
        pot.thePlantType = -1;
        pot.theZombieType = (int)leaders[UnityEngine.Random.Range(0, leaders.Count)];
        return true;
    }

    public static void SetPots(ChallengeLevel theBoardLevel)
    {
        if (theBoardLevel == ChallengeLevel.PVPScaryPot)
        {
            SetPVPPots();
            return;
        }

        if (!LevelManager.TryGetLevelData(LevelType.Challenge, (int)theBoardLevel, out var data)
            || !(data is ScaryPotLevel level))
            return;

        var plants = GetShuffledTypes(level.Plants);
        var zombies = GetShuffledTypes(level.Zombies);
        int firstColumn = level.EmptyColumns;
        int columns = level.NumberOfColumns;
        int rows = level.NumberOfRows;
        var board = Board.Instance;
        if (board == null || firstColumn < 0 || columns <= 0 || rows <= 0
            || columns > board.columnNum - firstColumn || rows > board.roadNum)
            return;

        var cells = new List<int>(columns * rows);
        for (int cell = 0; cell < columns * rows; cell++)
            cells.Add(cell);

        int green = level.GreenCount;
        int obsidian = level.ObsidianCount;
        while (plants.Count > 0 && cells.Count > 0)
        {
            int cell = TakeRandomCell(cells);
            var type = GridItemType.ScaryPot;
            if (green > 0)
            {
                type = GridItemType.ScaryPot_plant;
                green--;
            }
            else if (obsidian > 0)
            {
                type = GridItemType.ScaryPot_obsidian;
                obsidian--;
            }
            CreateScaryPot(plants.Dequeue(), firstColumn + cell % columns, cell / columns, type);
        }

        int hypno = level.HypnoCount;
        while (zombies.Count > 0 && cells.Count > 0)
        {
            int cell = TakeRandomCell(cells);
            var type = hypno-- > 0 ? GridItemType.ScaryPot_hypnoZombie : GridItemType.ScaryPot;
            CreateScaryPot(zombies.Dequeue(), firstColumn + cell % columns, cell / columns, type);
        }
    }

    private static int TakeRandomCell(List<int> cells)
    {
        int index = UnityEngine.Random.Range(0, cells.Count);
        int cell = cells[index];
        cells.RemoveAt(index);
        return cell;
    }

    public static void SetPVPPots()
    {
        var board = Board.Instance;
        if (board == null) return;

        for (int column = 3; column < board.columnNum; column++)
        {
            for (int row = 0; row < board.roadNum; row++)
            {
                var zombieType = GetRandomZombieType();
                if ((int)zombieType >= 200 && UnityEngine.Random.Range(0, 2) == 0)
                    zombieType = GetRandomZombieType();
                CreateScaryPot(zombieType, column, row);
            }
        }
    }
}
