using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

internal sealed class Port41Round8BattleFixture : IDisposable
{
    private readonly GameObject root = new GameObject("E12 combat scene");
    private readonly Board previousBoard = global::Board.Instance;
    private readonly GameObject previousBoardObject = GameAPP.board;
    private readonly GameObject previousGame = GameAPP.gameAPP;
    private readonly GameObject previousCanvasUp = GameAPP.canvasUp;
    private readonly Mouse previousMouse = Mouse.Instance;
    private readonly CreateZombie previousZombieFactory = CreateZombie.Instance;
    private readonly CreatePlant previousPlantFactory = CreatePlant.Instance;
    private readonly CreateBullet previousBulletFactory = CreateBullet.Instance;
    private readonly CreateCoin previousCoinFactory = CreateCoin.Instance;
    private readonly Port41RuntimeCoordinator previousCoordinator = Port41RuntimeCoordinator.Instance;
    private readonly List<SoundCtrl> previousSounds = GameAPP.sound;
    private readonly UnityEngine.Random.State previousRandom = UnityEngine.Random.state;
    private readonly int previousStatus = GameAPP.theGameStatus;
    private readonly int previousDifficulty = GameAPP.difficulty;
    private readonly int previousBoardType = GameAPP.theBoardType;
    private readonly int previousBoardLevel = GameAPP.theBoardLevel;
    public readonly Board Board;

    public Port41Round8BattleFixture()
    {
        GameAPP.theBoardType = 0;
        GameAPP.theBoardLevel = 1;
        GameAPP.theGameStatus = 0;
        GameAPP.difficulty = 2;
        GameAPP.sound = new List<SoundCtrl>();
        GameAPP.gameAPP = root;
        GameAPP.canvasUp = new GameObject("Dormant tutorial");
        GameAPP.canvasUp.transform.SetParent(root.transform, false);
        GameAPP.canvasUp.SetActive(false);
        GameAPP.board = new GameObject("Live lawn");
        GameAPP.board.transform.SetParent(root.transform, false);
        Board = GameAPP.board.AddComponent<Board>();
        // Keep user input and scheduled background waves out of these isolated encounters.
        Board.enabled = false;
        Board.droppedAwardOrOver = true;
        Mouse.Instance.enabled = false;
        Board.roadNum = 6;
        for (int index = 0; index < 2 + Board.roadNum; index++)
            new GameObject("Lane plane").transform.SetParent(Board.transform, false);
        Board.roadType[4] = 1;
        for (int column = 0; column < Board.boxType.GetLength(0); column++)
            Board.boxType[column, 4] = 1;
        if (previousCoordinator == null)
            root.AddComponent<Port41RuntimeCoordinator>();
    }

    public Plant Place(int id, int column, int row = 0)
    {
        GameObject instance = Board.createPlant.SetPlant(column, row, id);
        Require(instance != null && instance.TryGetComponent<Plant>(out _)
            && Array.IndexOf(Board.plantArray, instance) >= 0,
            $"E12 factory must register plant {id} at ({column}, {row}).");
        return instance.GetComponent<Plant>();
    }

    public Zombie Spawn(int id, int row, float x)
    {
        GameObject instance = Board.createZombie.SetZombie(0, row, id, x);
        Require(instance != null && instance.TryGetComponent<Zombie>(out _)
            && Board.zombieArray.Contains(instance),
            $"E12 factory must register zombie {id} in row {row}.");
        return instance.GetComponent<Zombie>();
    }

    public void Dispose()
    {
        foreach (var sound in GameAPP.sound.ToArray())
            if (sound != null)
                Object.DestroyImmediate(sound.gameObject);
        Object.DestroyImmediate(root);
        global::Board.Instance = previousBoard;
        GameAPP.board = previousBoardObject;
        GameAPP.gameAPP = previousGame;
        GameAPP.canvasUp = previousCanvasUp;
        Mouse.Instance = previousMouse;
        CreateZombie.Instance = previousZombieFactory;
        CreatePlant.Instance = previousPlantFactory;
        CreateBullet.Instance = previousBulletFactory;
        CreateCoin.Instance = previousCoinFactory;
        Port41RuntimeCoordinator.Instance = previousCoordinator;
        GameAPP.sound = previousSounds;
        GameAPP.theGameStatus = previousStatus;
        GameAPP.difficulty = previousDifficulty;
        GameAPP.theBoardType = previousBoardType;
        GameAPP.theBoardLevel = previousBoardLevel;
        UnityEngine.Random.state = previousRandom;
    }
}
