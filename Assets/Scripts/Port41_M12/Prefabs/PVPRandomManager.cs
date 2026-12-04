using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using PlantType = MixData.PlantType;
using BulletType = CreateBullet.BulletType;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;

public class PVPRandomManager : MonoBehaviour
{
    public static PVPRandomManager Instance;
    public Board board;
    public float sun;
    public List<TextMeshPro> texts = new List<TextMeshPro>();
    private readonly List<Vector2Int> playerPlantGrids = new List<Vector2Int>();
    private readonly List<Vector2Int> playerZombieGrids = new List<Vector2Int>();
    private readonly List<Vector2Int> aiPlantGrids = new List<Vector2Int>();
    private readonly List<Vector2Int> aiZombieGrids = new List<Vector2Int>();
    public int p1Health = 10;
    public int p2Health = 10;
    private float speed = 1f;
    private float timer;
    private float timerUntilStart = 15f;

    private bool InActivePlay => isActiveAndEnabled && board != null && board == Board.Instance && !board.over
        && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame;

    private void Awake()
    {
        if (board == null) board = GetComponentInParent<Board>();
    }

    private void OnEnable() => Instance = this;

    private void OnDisable()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        if (board == null) board = Board.Instance;
        p1Health = 10;
        p2Health = 10;
        playerPlantGrids.Clear();
        playerZombieGrids.Clear();
        aiPlantGrids.Clear();
        aiZombieGrids.Clear();
        if (board == null) return;
        sun = 500f;
        int divider = board.config?.redLineColumn ?? 5;
        for (int col = 0; col < board.columnNum; col++)
        {
            for (int row = 0; row < board.roadNum; row++)
            {
                bool left = col < divider;
                bool top = row < 3;
                bool plantSide = top && left;
                bool zombieSide = !top && !left;
                var cells = top ? (left ? playerPlantGrids : aiZombieGrids)
                    : (left ? aiPlantGrids : playerZombieGrids);
                var cell = new Vector2Int(col, row);
                cells.Add(cell);
                var guard = new GameObject("PVP planting rule").AddComponent<PVPRandomPlantingRule>();
                guard.transform.SetParent(board.transform, false);
                guard.Initialize(board, cell, plantSide, zombieSide);
                Board.TrackInstance(ref board.griditemArray, guard.gameObject);
            }
        }
        GameAPP.ChangeMusic(MusicType.UltimateBattle);
        InGameText.Instance?.ShowText("PVP随机模式开始", 3f, false);
    }

    private void Update()
    {
        if (!InActivePlay) return;
        for (int i = 0; i < texts.Count; i++)
        {
            if (texts[i] != null)
                texts[i].text = $"{p1Health} : {p2Health}";
        }
        if (timerUntilStart > 0f)
        {
            timerUntilStart -= Time.deltaTime;
            if (Lawnf.GetAllPlants(board).Count == 0 && timerUntilStart > 0f) return;
            timerUntilStart = 0f;
            InGameText.Instance?.TimeOver();
        }
        speed = Mathf.Min(10f, speed + Time.deltaTime * 0.01f);
        timer -= Time.deltaTime * speed;
        if (timer <= 0f)
        {
            timer += 1f;
            sun += 37.5f;
            board.GetSun(25f, true);
        }
        if (sun >= 200f)
        {
            sun -= 200f;
            PlacePlantPresent(aiPlantGrids);
            PlaceZombiePresent(aiZombieGrids);
        }
    }

    internal void BuildHand(InitBoard init)
    {
        foreach (int type in new[] { 256, 250 })
            for (int i = 0; i < 6; i++)
            {
                var card = init.CreateCard(type, true, true, false);
                if (card == null) continue;
                card.theSeedCost = 100;
                card.fullCD = 7.5f;
            }
        foreach (var action in new[] { FunctionCardType.RandomPlacePlantCard, FunctionCardType.RandomPlaceZombieCard })
        {
            var card = init.CreateCard(action);
            if (card != null) card.theSeedCost = 100;
        }
    }

    private bool PlacePlantPresent(List<Vector2Int> cells)
    {
        if (board.createPlant == null || GameAPP.plantPrefab[256] == null) return false;
        var available = cells.Where(cell => !Lawnf.Get1x1Plants(cell.x, cell.y)
            .Any(p => p != null && (p.thePlantType == 256 || Lawnf.IsUltiPlant(p.thePlantType)))).ToList();
        if (available.Count == 0) return false;
        var pos = available.GetRandom();
        foreach (var plant in Lawnf.Get1x1Plants(pos.x, pos.y))
            if (plant != null) plant.Die();
        return board.createPlant.SetPlant(pos.x, pos.y, 256, isFreeSet: true) != null;
    }

    private bool PlaceZombiePresent(List<Vector2Int> cells)
    {
        if (cells.Count == 0 || board.createPlant == null) return false;
        var pos = cells.GetRandom();
        return board.createPlant.SetPlant(pos.x, pos.y, 250, isFreeSet: true) != null;
    }

    public bool PlayerSetPlant() => InActivePlay && PlacePlantPresent(playerPlantGrids);
    public void PlayerSetZombie() { if (InActivePlay) PlaceZombiePresent(playerZombieGrids); }

    private void DamagePlayer1()
    {
        if (board == null) return;
        p1Health--;
        if (p1Health <= 0)
        {
            UIMgr.EnterLoseMenu("");
            return;
        }
        for (int r = 0; r < Math.Min(3, board.roadNum); r++)
            board.boardAction?.CreateFireLine(r, 1000000, true, false, true);
    }

    private void DamagePlayer2()
    {
        if (board == null) return;
        p2Health--;
        if (p2Health <= 0 && !board.droppedAwardOrOver)
        {
            board.droppedAwardOrOver = true;
            Lawnf.SetAward(board, Vector2.zero, true);
            return;
        }
        for (int r = 3; r < board.roadNum; r++)
            board.boardAction?.CreateFireLine(r, 1000000, true, false, true);
    }

    public void ZombieEnterHouse(Zombie zombie)
    {
        if (!InActivePlay || zombie == null || zombie.board != board) return;
        if (zombie.theZombieRow >= 3)
        {
            sun += 500f;
            board.theWave++;
            DamagePlayer2();
        }
        else
        {
            board.GetSun(500f, true);
            DamagePlayer1();
        }
    }
}

internal sealed class PVPRandomPlantingRule : GridItem
{
    private bool plantSide;
    private bool zombieSide;

    internal void Initialize(Board owner, Vector2Int cell, bool allowPlant, bool allowZombie)
    {
        board = owner;
        theItemColumn = cell.x;
        theItemRow = cell.y;
        itemType = 26;
        theItemType = (GridItemType)itemType;
        plantSide = allowPlant;
        zombieSide = allowZombie;
    }

    public override bool CanPlant(int seedType) => seedType switch
    {
        256 => plantSide,
        250 => zombieSide,
        _ => true
    };
}
