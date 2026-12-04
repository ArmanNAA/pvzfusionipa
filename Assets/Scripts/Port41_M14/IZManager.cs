using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class IZManager : MonoBehaviour
{
    public class AICard
    {
        public PlantType thePlantType;
        public int cost;
        public float cd;
        public float fullcd;
        public bool Avaliable => cd <= 0f && Board.Instance != null && Board.Instance.theSun > cost;

        public void Update()
        {
            cd = Mathf.Max(0f, cd - Time.deltaTime);
        }

        public bool Use(int column, int row)
        {
            var owner = Board.Instance;
            if (owner == null || CreatePlant.Instance == null) return false;
            if (CreatePlant.Instance.SetPlant(Mathf.Max(0, column), row, (int)thePlantType) == null) return false;
            cd = fullcd;
            owner.UseSun(cost);
            return true;
        }
    }

    public Board board;
    public List<AICard> cards = new List<AICard>();
    public int sunCount;
    public int[] damageLevel;
    public int[] dangerLevel;
    public int[] subLevel;
    public Zombie[] leftestZombie;
    public int minValue;
    public int targetRow;
    private float timer = 30f;
    private static readonly PlantType[] plantHand =
    {
        PlantType.SunFlower, PlantType.Peashooter, PlantType.CherryBomb,
        PlantType.WallNut, PlantType.PotatoMine, PlantType.Chomper
    };

    private void ActionUpdate()
    {
        foreach (var card in cards)
        {
            if (card == null || !card.Avaliable) continue;
            switch (card.thePlantType)
            {
                case PlantType.SunFlower:
                    if (sunCount <= 10)
                    {
                        for (int row = 0; row < board.roadNum; row++)
                            if (card.Use(0, row)) break;
                    }
                    if (board.theSun <= 150) return;
                    break;
                case PlantType.Peashooter:
                    if (board.enermyCount > 0)
                    {
                        for (int column = 1; column <= 3; column++)
                            if (card.Use(column, targetRow)) break;
                    }
                    break;
                case PlantType.CherryBomb:
                    var shooter = board.boardEntity?.plantHead?.Find(CanFuseWithCherry);
                    if (shooter != null) card.Use(shooter.thePlantColumn, shooter.thePlantRow);
                    break;
                case PlantType.PotatoMine:
                case PlantType.WallNut:
                case PlantType.Chomper:
                    var zombie = leftestZombie[targetRow];
                    if (board.enermyCount > 0 && zombie != null)
                    {
                        int distance = card.thePlantType == PlantType.PotatoMine ? 5 : 1;
                        card.Use(zombie.Column - distance, targetRow);
                    }
                    break;
            }
        }
    }

    private static bool CanFuseWithCherry(Plant plant) => plant != null && plant.thePlantHealth > 0
        && (PlantType)plant.thePlantType is PlantType.Peashooter or PlantType.DoubleShooter
            or PlantType.GatlingPea or PlantType.SplitPea;

    private void Awake()
    {
        if (board == null) board = Board.Instance;
    }
    private void CardUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        foreach (var card in cards) card?.Update();
    }
    private void InitCards()
    {
        if (cards == null) cards = new List<AICard>();
        cards.Clear();
        foreach (var pt in plantHand)
        {
            var pd = PlantDataManager.GetPlantData((int)pt);
            cards.Add(new AICard
            {
                thePlantType = pt,
                cost = Mathf.RoundToInt(pd.cardPrice),
                fullcd = pd.coolDownTime,
                cd = 0f,
            });
        }
    }
    public void InitZombieCard()
    {
        var initBoard = InitBoard.Instance;
        if (initBoard == null) return;
        AddZombieCard(initBoard, ZombieType.NormalZombie, -25, 3f);
        AddZombieCard(initBoard, (ZombieType)2, -50, 6f);
        AddZombieCard(initBoard, (ZombieType)4, -75, 10f);
    }

    private void AddZombieCard(InitBoard init, ZombieType type, int cost, float cooldown)
    {
        var card = init.CreateZombieCard(type, cost);
        if (card == null) return;
        card.onSetZombie += _ => StartCoroutine(Cooldown(card, cooldown));
    }

    private IEnumerator Cooldown(IZECard card, float seconds)
    {
        card.gameObject.SetActive(false);
        yield return new WaitForSeconds(seconds);
        if (card != null) card.gameObject.SetActive(true);
    }
    private void ObservalUpdate()
    {
        var b = board != null ? board : Board.Instance;
        if (b == null) return;
        int rows = Mathf.Max(1, b.roadNum);
        sunCount = 0;
        if (damageLevel == null || damageLevel.Length != rows || dangerLevel == null || dangerLevel.Length != rows
            || subLevel == null || subLevel.Length != rows || leftestZombie == null || leftestZombie.Length != rows)
        {
            damageLevel = new int[rows];
            dangerLevel = new int[rows];
            subLevel = new int[rows];
            leftestZombie = new Zombie[rows];
        }
        else
        {
            Array.Clear(damageLevel, 0, rows);
            Array.Clear(dangerLevel, 0, rows);
            Array.Clear(leftestZombie, 0, rows);
        }
        if (b.plantArray != null)
        {
            foreach (var obj in b.plantArray)
            {
                if (obj == null || !obj.TryGetComponent<Plant>(out var plant) || plant.thePlantHealth <= 0) continue;
                int row = plant.thePlantRow;
                if (row < 0 || row >= rows) continue;
                switch ((PlantType)plant.thePlantType)
                {
                    case PlantType.SunFlower: sunCount++; break;
                    case PlantType.TwinFlower: sunCount += 2; break;
                    case PlantType.Peashooter: damageLevel[row]++; break;
                    case PlantType.Cherryshooter:
                    case PlantType.DoubleShooter: damageLevel[row] += 2; break;
                    case PlantType.DoubleCherry:
                    case PlantType.GatlingPea: damageLevel[row] += 4; break;
                    case PlantType.CherryGatling: damageLevel[row] += 8; break;
                    case PlantType.SplitPea: damageLevel[row] += 3; break;
                    case PlantType.CherrySplit: damageLevel[row] += 6; break;
                }
            }
        }
        if (b.zombieArray != null)
        {
            for (int i = 0; i < b.zombieArray.Count; i++)
            {
                var zGo = b.zombieArray[i];
                var z = zGo != null ? zGo.GetComponent<Zombie>() : null;
                if (z == null || z.theStatus == 1 || z.isMindControlled) continue;
                int r = z.theZombieRow;
                if (r < 0 || r >= rows) continue;
                dangerLevel[r] += InitZombieList.GetPoint((ZombieType)z.theZombieType);
                if (leftestZombie[r] == null || z.transform.position.x < leftestZombie[r].transform.position.x)
                    leftestZombie[r] = z;
            }
        }
        targetRow = 0;
        minValue = int.MaxValue;
        for (int row = 0; row < rows; row++)
        {
            subLevel[row] = damageLevel[row] - dangerLevel[row];
            if (subLevel[row] >= minValue) continue;
            minValue = subLevel[row];
            targetRow = row;
        }
    }
    private void Start()
    {
        if (board == null) board = Board.Instance;
        InitCards();
        InitZombieCard();
    }
    private void Update()
    {
        if (board == null || board != Board.Instance || board.over || board.droppedAwardOrOver
            || GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame) return;
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer += 30f;
            board.config.zombieHealthMultiplier += 0.5f;
        }
        CardUpdate();
        ObservalUpdate();
        ActionUpdate();
    }
}
