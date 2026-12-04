using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using AdvBuffData;
using AutoChess;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using UnityEngine;
using PlantType = MixData.PlantType;

public static class Port41Round17RealGameplayTests
{
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException($"[R17 FAIL] {message}");
    }

    public static void Run()
    {
        TestStaticNoDisguisedNoops();
        TestAll79AdvBuffs();
        TestEventNodesRealExecution();
        TestAutoChessSystems();
        TestDrawCardPity();
        TestChessRules();
        TestJigsawJigColor();
        TestMinesweeperSolver();
        Debug.Log("[R17 EDITMODE PASS] Verified static NOOP-free B2-W8, 79 AdvBuffs, EventNodes, AutoChess, DrawCard pity, Chess rules, Jigsaw JigColor, MinesweeperSolver.");
    }

    private static void TestStaticNoDisguisedNoops()
    {
        string scriptsRoot = Path.Combine(Application.dataPath, "Scripts");
        string[] batches = { "Port41_B2", "Port41_B3", "Port41_B4", "Port41_W5", "Port41_W6", "Port41_W7", "Port41_W8" };
        int hits = 0;
        foreach (string b in batches)
        {
            string dir = Path.Combine(scriptsRoot, b);
            if (!Directory.Exists(dir)) continue;
            foreach (string file in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                if (Regex.IsMatch(text, @"(?<![\w.])(?:this\.)?transform\.position\s*=\s*(?:this\.)?transform\.position\s*;")
                    || text.Contains("_ = board;", StringComparison.Ordinal)
                    || text.Contains("Unity lifecycle hook", StringComparison.Ordinal)
                    || text.Contains("transform.Rotate(0f, 0f, 0f)", StringComparison.Ordinal)
                    || text.Contains("gameObject.SetActive(gameObject.activeSelf)", StringComparison.Ordinal))
                {
                    hits++;
                    Debug.LogError($"Disguised NO-OP found in {file}");
                }
            }
        }
        Require(hits == 0, $"Expected 0 disguised NO-OP files in Port41_B2..W8, found {hits}.");
    }

    private static void TestAll79AdvBuffs()
    {
        var boardGo = new GameObject("R17_BuffBoard");
        var board = boardGo.AddComponent<Board>();
        board.createPlant = boardGo.AddComponent<CreatePlant>();
        Board.Instance = board;
        GameAPP.board = boardGo;
        try
        {
            Type baseType = typeof(BaseBuff<AdvBuff>);
            var buffTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .Where(t => !t.IsAbstract && baseType.IsAssignableFrom(t) && t.Namespace == "AdvBuffData")
                .ToList();

            Require(buffTypes.Count >= 79, $"Expected >=79 concrete AdvBuffData subclasses, found {buffTypes.Count}.");

            var seenIds = new HashSet<AdvBuff>();
            int nonEmptySelectCount = 0;
            foreach (Type bt in buffTypes)
            {
                var inst = (BaseBuff<AdvBuff>)Activator.CreateInstance(bt);
                AdvBuff id = inst.BuffType;
                Require(seenIds.Add(id), $"Duplicate or overridden-failed BuffType {id} on {bt.Name} (polymorphic virtual check!).");

                int sunBefore = board.theSun;
                inst.OnSelect(board);
                inst.OnBoardStart(board);
                if (board.theSun != sunBefore) nonEmptySelectCount++;
            }
            Require(seenIds.Count >= 79, $"Expected >=79 distinct AdvBuff IDs, got {seenIds.Count}.");
            Require(nonEmptySelectCount >= 1, "Expected at least one AdvBuff OnSelect to modify board sun.");
        }
        finally
        {
            Board.Instance = null;
            GameAPP.board = null;
            UnityEngine.Object.DestroyImmediate(boardGo);
        }
    }

    private static void TestEventNodesRealExecution()
    {
        var graph = EventNodeGraph.CreateCurrent();
        var f1 = graph.AddNode<FloatValueNode>(Vector2.zero);
        var f2 = graph.AddNode<FloatValueNode>(Vector2.right);
        f1.value = 2.5f;
        f2.value = 4.0f;
        var add = graph.AddNode<AddNode>(Vector2.up);
        graph.Connect(f1.nodeId, f1.value_PortName, add.nodeId, add.a_PortName);
        graph.Connect(f2.nodeId, f2.value_PortName, add.nodeId, add.b_PortName);
        graph.BuildCache();

        using (var rt = new EventNodeRuntime(graph))
        {
            float sum = add.GetPortValue(add.result_PortName, 0f);
            Require(Mathf.Approximately(sum, 6.5f), $"AddNode expected 6.5, got {sum}.");

            var i1 = graph.AddNode<IntValueNode>(Vector2.zero);
            var i2 = graph.AddNode<IntValueNode>(Vector2.right);
            i1.value = 7;
            i2.value = 8;
            var iAdd = graph.AddNode<IntAddNode>(Vector2.down);
            iAdd.a_PortName = "a";
            iAdd.b_PortName = "b";
            iAdd.result_PortName = "result";
            graph.Connect(i1.nodeId, "value", iAdd.nodeId, "a");
            graph.Connect(i2.nodeId, "value", iAdd.nodeId, "b");
            graph.BuildCache();
            int isum = iAdd.GetPortValue("result", 0);
            Require(isum == 15, $"IntAddNode expected 15, got {isum}.");

            int diagBefore = EventNodeDiagnostics.Entries.Count;
            EventNodeDiagnostics.Record("r17", "test", "diagnostic verify", true);
            Require(EventNodeDiagnostics.Entries.Count > diagBefore, "EventNodeDiagnostics.Record failed to append entry.");
        }
    }

    private static void TestAutoChessSystems()
    {
        string sandbox = Port41VerificationPaths.Scratch("port41-autochess-" + Guid.NewGuid().ToString("N"));
        using var saveScope = AutoChessSaveSystem.UseTestSaveDirectory(sandbox);
        var go = new GameObject("R17_AutoChess");
        var eco = go.AddComponent<EconomyManager>();
        var shop = go.AddComponent<ShopManager>();
        var round = go.AddComponent<RoundManager>();
        var syn = go.AddComponent<SynergyManager>();
        var save = go.AddComponent<AutoChessSaveSystem>();
        int prevStatus = GameAPP.theGameStatus;
        GameAPP.theGameStatus = 0;

        try
        {
            typeof(EconomyManager).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(eco, null);
            typeof(ShopManager).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(shop, null);
            typeof(RoundManager).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(round, null);
            typeof(SynergyManager).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(syn, null);
            typeof(AutoChessSaveSystem).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(save, null);

            eco.EarnGold(10);
            int goldBeforeExp = eco.CurrentGold;
            Require(shop.BuyExperience(), "ShopManager.BuyExperience should delegate to EconomyManager.BuyExp and succeed.");
            Require(eco.CurrentGold == goldBeforeExp - eco.ExpCost, "BuyExperience must deduct ExpCost gold.");
            Require(shop.RerollCountThisRound == 0, "BuyExperience must NOT falsely increment rerollCountThisRound.");

            shop.RefreshShop();
            Require(shop.CurrentShopPlants.Count == 5, "RefreshShop should populate 5 slots.");
            Require(shop.CurrentShopPlants[0] != null && !string.IsNullOrEmpty(shop.CurrentShopPlants[0].Title),
                "Shop PlantData subclass override Title must resolve polymorphically (not empty base Title).");
            int goldBeforeBuy = eco.CurrentGold;
            var bought = shop.PurchasePlant(0);
            Require(bought != null && eco.CurrentGold == goldBeforeBuy - bought.Cost, "PurchasePlant must buy slot 0 and spend its exact Cost.");
            Require(shop.CurrentShopPlants[0] == null, "Purchased shop slot must clear to null.");

            int hpBeforeLoss = eco.CurrentHealth;
            round.ChangeStatus(RoundPhase.Settlement, false);
            Require(eco.CurrentHealth < hpBeforeLoss, "RoundManager losing settlement must damage EconomyManager health.");

            Require(save.SaveGame(0, "R17Check"), "AutoChessSaveSystem.SaveGame failed.");
            eco.ResetGameData();
            Require(save.LoadGame(0), "AutoChessSaveSystem.LoadGame failed.");
        }
        finally
        {
            save.DeleteSave(0);
            GameAPP.theGameStatus = prevStatus;
            UnityEngine.Object.DestroyImmediate(go);
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
    }

    private static void TestDrawCardPity()
    {
        var go = new GameObject("R17_DrawCard");
        var dc = go.AddComponent<DrawCardManager>();
        var randomState = UnityEngine.Random.state;
        try
        {
            dc.InitializePools();
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            var manager = typeof(DrawCardManager);
            var pityCount = manager.GetField("pullsSinceUltimate", fields);
            var hasPulledUltimate = manager.GetField("hasPulledUltimate", fields);
            Require(pityCount != null && hasPulledUltimate != null, "DrawCardManager tracks the hard-pity state.");

            const PlantType featured = PlantType.UltimateTallNut;
            dc.SetUpPlant(featured);
            pityCount.SetValue(dc, 89);
            var guaranteed = dc.Pull(1);
            Require(guaranteed.SequenceEqual(new[] { featured }) && (int)pityCount.GetValue(dc) == 0
                && (bool)hasPulledUltimate.GetValue(dc),
                "DrawCardManager guarantees the featured plant on the first hard-pity draw and resets its counter.");

            var eligible = new HashSet<PlantType> { featured };
            foreach (string name in new[] { "normalPool", "weakPool", "strongPool" })
            {
                var pool = manager.GetField(name, fields)?.GetValue(dc) as List<PlantType>;
                Require(pool != null, $"DrawCardManager initializes {name}.");
                eligible.UnionWith(pool);
            }
            var pulls = dc.Pull(90);
            Require(pulls != null && pulls.Count == 90 && pulls.All(eligible.Contains),
                "DrawCardManager.Pull(90) returns 90 draws from its initialized pools and featured plant.");
        }
        finally
        {
            UnityEngine.Random.state = randomState;
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    private static void TestChessRules()
    {
        var go = new GameObject("R17_Chess");
        var cm = go.AddComponent<ChessManager>();
        var chessGo = new GameObject("Piece");
        var p = chessGo.AddComponent<Plant>();
        var chess = chessGo.AddComponent<Chess>();
        chess.plant = p;
        p.thePlantColumn = 1;
        p.thePlantRow = 2;
        try
        {
            Require(cm.Rule_车(chess, 5, 2) && !cm.Rule_车(chess, 2, 3), "Chess Rule_车 rook straight-line check.");
            Require(cm.Rule_马(chess, 3, 3) && !cm.Rule_马(chess, 3, 4), "Chess Rule_马 knight L-move check.");
            Require(cm.Rule_将(chess, 2, 2) && !cm.Rule_将(chess, 4, 2), "Chess Rule_将 palace constraint check.");
            Require(cm.Rule_士(chess, 2, 1) && !cm.Rule_士(chess, 2, 2), "Chess Rule_士 diagonal check.");
            Require(cm.Rule_象(chess, 3, 0) && !cm.Rule_象(chess, 6, 2), "Chess Rule_象 river boundary check.");
            Require(cm.Rule_兵(chess, 2, 2) && !cm.Rule_兵(chess, 0, 2), "Chess Rule_兵 forward check.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(chessGo);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    private static void TestJigsawJigColor()
    {
        Require(JigsawManager.GetJigColor((JigsawType)2) == new Color(1f, 0f, 1f, 1f), "JigsawManager.GetJigColor mismatch.");
        Require(JigsawManager.GetJigName((JigsawType)2) == "伤害", "JigsawManager.GetJigName mismatch.");
        Require(JigsawManager.GetJigIndex((JigsawType)5) == 3, "JigsawManager.GetJigIndex mismatch.");
    }

    private static void TestMinesweeperSolver()
    {
        bool[,] solvable = new bool[4, 4];
        solvable[3, 3] = true;
        Require(MinesweeperSolver.IsSolvable(solvable, 0, 0), "MinesweeperSolver must prove trivial single-mine 4x4 grid solvable.");
        bool[,] mineOnStart = new bool[4, 4];
        mineOnStart[0, 0] = true;
        Require(!MinesweeperSolver.IsSolvable(mineOnStart, 0, 0), "MinesweeperSolver must reject mine on first-click cell.");
    }

    public static IEnumerator RunLive()
    {
        var steps = new[]
        {
            TestGame2048Live(),
            TestSnakeLive(),
            TestBejeweledLive(),
            TestMinesweeperLive(),
            TestFruitNinjaLive(),
            TestZumaLive(),
            TestFlagshipW8Live(),
            TestShootingTouchSessionLive(),
        };
        foreach (var step in steps)
        {
            try
            {
                while (step.MoveNext())
                    yield return step.Current;
            }
            finally
            {
                (step as IDisposable)?.Dispose();
            }
        }
        Debug.Log("[R17 PLAYMODE PASS] Verified Game2048 slide/merge/spawn, Snake eat/grow, Bejeweled match-3 clear/refill, Minesweeper 0-cascade, FruitNinja slice/score, Zuma insert/destroy, W8 combat, Shooting touch session.");
    }

    private static Board CreateTestBoard(out GameObject boardGo, int rows = 5)
    {
        Require(GameLevel.Scene.SceneManager.TryCreateBoard(SceneType.Day, out var board, out var err) && board != null,
            $"CreateTestBoard TryCreateBoard failed: {err}");
        boardGo = board.gameObject;
        board.roadNum = rows;
        if (board.boxType.GetLength(1) < rows)
            board.boxType = new int[Mathf.Max(9, board.boxType.GetLength(0)), rows];
        if (boardGo.GetComponent<Mouse>() == null) boardGo.AddComponent<Mouse>();
        GameAPP.theGameStatus = 0;
        board.EnsureGridSystem();
        return board;
    }

    private static Plant SpawnDummyPlant(Board board, int col, int row, int typeId)
    {
        var go = new GameObject($"P_{typeId}_{col}_{row}");
        go.transform.SetParent(board.transform, false);
        go.transform.position = new Vector3(Lawnf.GetBoxXFromColumn(col), Lawnf.GetBoxYFromRow(row), 0f);
        var shadow = new GameObject("Shadow");
        shadow.transform.SetParent(go.transform, false);
        var p = go.AddComponent<Plant>();
        p.board = board;
        p.thePlantColumn = col;
        p.thePlantRow = row;
        p.thePlantType = typeId;
        p.thePlantMaxHealth = 300;
        p.thePlantHealth = 300;
        for (int i = 0; i < board.plantArray.Length; i++)
        {
            if (board.plantArray[i] == null) { board.plantArray[i] = go; break; }
        }
        board.EnsureGridSystem();
        return p;
    }

    private static IEnumerator TestGame2048Live()
    {
        var board = CreateTestBoard(out var boardGo, 4);
        int startSun = board.theSun;
        var mgr = boardGo.AddComponent<Game2048Manager>();
        var p1 = SpawnDummyPlant(board, 0, 0, 0);
        SpawnDummyPlant(board, 2, 0, 0);
        yield return null;
        try
        {
            var swipeMethod = typeof(Game2048Manager).GetMethod("Swipe", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Require((bool)swipeMethod.Invoke(mgr, new object[] { M16SwipeDirection.Left }), "Game2048 Swipe Left failed.");
            Require(mgr.MoveInProgress, "Game2048 MoveInProgress must be true immediately after Swipe.");
            yield return null;
            yield return null;
            Require(!mgr.MoveInProgress, "Game2048 MoveInProgress must clear after slide frame.");
            var merged = Lawnf.GetAllPlants(board).FirstOrDefault(p => p != null && p.thePlantColumn == 0 && p.thePlantRow == 0);
            Require(merged != null && merged.thePlantType == 1001, $"Game2048 merge expected upgraded type 1001 at (0,0), got {(merged != null ? merged.thePlantType : -1)}.");
            Require(board.theSun > startSun, "Game2048 merge must award sun score.");
            int alive = Lawnf.GetAllPlants(board).Count;
            Require(alive == 2, $"Game2048 after merge(2->1) + SetPlant(+1) should have 2 plants, got {alive}.");
        }
        finally
        {
            Board.Instance = null;
            GameAPP.board = null;
            UnityEngine.Object.DestroyImmediate(boardGo);
        }
        yield return null;
    }

    private static IEnumerator TestSnakeLive()
    {
        var board = CreateTestBoard(out var boardGo, 5);
        var snake = boardGo.AddComponent<SnakeManager>();
        yield return null;
        try
        {
            int startSun = board.theSun;
            var presentField = typeof(SnakeManager).GetField("present", BindingFlags.NonPublic | BindingFlags.Instance);
            var headField = typeof(SnakeManager).GetField("head", BindingFlags.NonPublic | BindingFlags.Instance);
            var bodyField = typeof(SnakeManager).GetField("body", BindingFlags.NonPublic | BindingFlags.Instance);
            var head = (Plant)headField.GetValue(snake);
            var present = (Present)presentField.GetValue(snake);
            var body = (List<Plant>)bodyField.GetValue(snake);
            Require(head != null && present != null, "Snake Start must spawn head and initial Present.");
            present.thePlantColumn = Mathf.Clamp(head.thePlantColumn + 1, 0, 8);
            present.thePlantRow = head.thePlantRow;
            typeof(SnakeManager).GetMethod("Swipe", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .Invoke(snake, new object[] { M16SwipeDirection.Right });
            int beforeCount = body.Count;
            typeof(SnakeManager).GetMethod("MoveBox", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(snake, new object[] { head.thePlantColumn, head.thePlantRow });
            Require(body.Count == beforeCount + 1, "Eating Present in Snake must grow body length.");
            Require(board.theSun > startSun, "Eating Present in Snake must increase sun score.");
        }
        finally
        {
            Board.Instance = null;
            GameAPP.board = null;
            UnityEngine.Object.DestroyImmediate(boardGo);
        }
        yield return null;
    }

    private static IEnumerator TestBejeweledLive()
    {
        var board = CreateTestBoard(out var boardGo, 5);
        var bjw = boardGo.AddComponent<BejeweledManager>();
        SpawnDummyPlant(board, 0, 0, 0);
        SpawnDummyPlant(board, 1, 0, 0);
        SpawnDummyPlant(board, 2, 0, 6);
        SpawnDummyPlant(board, 2, 1, 0);
        yield return null;
        try
        {
            int startSun = board.theSun;
            var swipeAtMethod = typeof(BejeweledManager).GetMethod("SwipeAt", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Require((bool)swipeAtMethod.Invoke(bjw, new object[] { 2, 1, M16SwipeDirection.Up }), "Bejeweled match-3 swap failed.");
            Require(bjw.combo >= 1 && (board.theSun > startSun
                || UnityEngine.Object.FindObjectsOfType<Coin>().Any(c => c != null && c.theCoinType == (int)ItemType.NormalSun)),
                "Bejeweled match-3 must clear 3-in-a-row, award sun or spawn NormalSun pickup, and increment combo.");
        }
        finally
        {
            Board.Instance = null;
            GameAPP.board = null;
            UnityEngine.Object.DestroyImmediate(boardGo);
        }
        yield return null;
    }

    private static IEnumerator TestMinesweeperLive()
    {
        var board = CreateTestBoard(out var boardGo);
        var ms = boardGo.AddComponent<MinesweeperManager>();
        ms.mineDensity = 0.1f;
        ms.enableNoGuessMode = false;
        ms.GenerateMinesweeper();
        yield return null;
        try
        {
            var c0 = ms.GetCell(0, 0);
            Require(c0 != null, "Minesweeper GenerateMinesweeper must create cell (0,0).");
            c0.ManualReveal();
            Require(ms.mineGrid != null && !ms.mineGrid[0, 0] && c0.SurroundingMines == 0,
                "Minesweeper protects the start cell and its in-bounds neighbours.");
            var expected = ExpectedMinesweeperCascade(ms.mineGrid);
            Require(expected.Count >= 4, "A zero in the corner must reach its in-bounds neighbours.");
            for (int r = 0; r < ms.mineGrid.GetLength(0); r++)
                for (int c = 0; c < ms.mineGrid.GetLength(1); c++)
                    Require(ms.GetCell(r, c)?.IsRevealed == expected.Contains((r, c)),
                        $"Minesweeper tap cascade differs from the generated mine map at ({r}, {c}).");
        }
        finally
        {
            Board.Instance = null;
            GameAPP.board = null;
            UnityEngine.Object.DestroyImmediate(boardGo);
        }
        yield return null;
    }

    private static HashSet<(int Row, int Col)> ExpectedMinesweeperCascade(bool[,] mines)
    {
        var revealed = new HashSet<(int Row, int Col)> { (0, 0) };
        bool grew;
        do
        {
            grew = false;
            foreach (var cell in revealed.ToArray())
            {
                var neighbours = MinesweeperNeighbours(mines, cell).ToArray();
                if (neighbours.Any(n => mines[n.Row, n.Col])) continue;
                foreach (var neighbour in neighbours)
                    grew |= revealed.Add(neighbour);
            }
        } while (grew);
        return revealed;
    }

    private static IEnumerable<(int Row, int Col)> MinesweeperNeighbours(bool[,] mines, (int Row, int Col) cell)
    {
        for (int row = Math.Max(0, cell.Row - 1); row <= Math.Min(mines.GetLength(0) - 1, cell.Row + 1); row++)
            for (int col = Math.Max(0, cell.Col - 1); col <= Math.Min(mines.GetLength(1) - 1, cell.Col + 1); col++)
                if ((row, col) != cell) yield return (row, col);
    }

    private static IEnumerator TestFruitNinjaLive()
    {
        var board = CreateTestBoard(out var boardGo, 5);
        var fn = boardGo.AddComponent<FruitNinjaManager>();
        yield return null;
        try
        {
            float startPoints = board.thePoints;
            var fruit = fn.SpawnFruit(FruitType.Melon, Vector2.zero, Vector2.up * 5f);
            Require(fruit != null, "FruitNinjaManager.SpawnFruit returned null.");
            fruit.Slice();
            Require(fn.comboCount >= 1 && board.thePoints > startPoints, "Slicing FruitObject must increment comboCount and award points.");
        }
        finally
        {
            Board.Instance = null;
            GameAPP.board = null;
            UnityEngine.Object.DestroyImmediate(boardGo);
        }
        yield return null;
    }

    private static IEnumerator TestZumaLive()
    {
        var board = CreateTestBoard(out var boardGo, 5);
        var path = boardGo.AddComponent<BezierPathController>();
        var zuma = boardGo.AddComponent<Zuma>();
        var shooter = boardGo.AddComponent<ZumaShooter>();
        yield return null;
        try
        {
            int startSun = board.theSun;
            zuma.ballSegmentList.Clear();
            var b1 = zuma.CreateBall(path.GetPosition(0.25f), Quaternion.identity, ZumaBall.BallType.BrownBall);
            var b2 = zuma.CreateBall(path.GetPosition(0.22f), Quaternion.identity, ZumaBall.BallType.BrownBall);
            b1.theBallStatus = b2.theBallStatus = ZumaBall.BallStatus.OnRoad;
            b1.progress = 0.25f;
            b2.progress = 0.22f;
            b1.Next = b2;
            b2.Pre = b1;
            zuma.ballSegmentList.Add(b1);

            var shot = zuma.CreateBall(b1.transform.position, Quaternion.identity, ZumaBall.BallType.BrownBall);
            shot.theBallStatus = ZumaBall.BallStatus.Moving;
            shooter.shootBallList.Add(shot);
            yield return null;
            yield return null;
            Require(board.theSun >= startSun + 75, $"Zuma 3-match insertion expected sun >= {startSun + 75}, got {board.theSun}.");
        }
        finally
        {
            Board.Instance = null;
            GameAPP.board = null;
            UnityEngine.Object.DestroyImmediate(boardGo);
        }
        yield return null;
    }

    private static IEnumerator TestFlagshipW8Live()
    {
        var board = CreateTestBoard(out var boardGo, 5);
        var zGo = new GameObject("R17_Zombie");
        zGo.transform.SetParent(boardGo.transform, false);
        zGo.transform.position = new Vector3(1.5f, Lawnf.GetBoxYFromRow(2), 0f);
        new GameObject("Shadow").transform.SetParent(zGo.transform, false);
        var zombie = zGo.AddComponent<Zombie>();
        zombie.board = board;
        zombie.theZombieRow = 2;
        zombie.theHealth = 500f;
        zombie.theMaxHealth = 500;
        board.zombieArray.Add(zGo);

        var pGo = new GameObject("R17_CursePumpkin");
        pGo.transform.SetParent(boardGo.transform, false);
        pGo.transform.position = new Vector3(0.5f, Lawnf.GetBoxYFromRow(2), 0f);
        new GameObject("Shadow").transform.SetParent(pGo.transform, false);
        var cp = pGo.AddComponent<CursePumpkin>();
        cp.board = board;
        cp.thePlantRow = 2;
        cp.thePlantColumn = 4;

        yield return null;
        try
        {
            var found = typeof(CursePumpkin).GetMethod("FindNearestZombieInRange", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(cp, new object[] { 14f, false }) as Zombie;
            Require(found == zombie, "W8 FindNearestZombieInRange must locate live zombie instead of returning null.");
            float hpBefore = zombie.theHealth;
            typeof(CursePumpkin).GetMethod("DoPortExplosion", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(cp, new object[] { 4f });
            Require(zombie.theHealth < hpBefore, "W8 DoPortExplosion must deal real damage to nearby zombies.");
        }
        finally
        {
            Board.Instance = null;
            GameAPP.board = null;
            UnityEngine.Object.DestroyImmediate(boardGo);
        }
        yield return null;
    }

    private static IEnumerator TestShootingTouchSessionLive()
    {
        int prevStatus = GameAPP.theGameStatus;
        ShootingManager session = null;
        string error = null;
        bool returned = false;
        try
        {
            bool started = ShootingManager.TryBeginTouchSession(null, () => returned = true, out session, out error);
            Require(started && session != null && string.IsNullOrEmpty(error), $"ShootingManager.TryBeginTouchSession failed: {error}");
            Require(session.TouchControls != null && session.ShootingPlayer != null, "Shooting touch session missing controls or player.");
            yield return null;
            session.CloseTouchSession(true);
            session = null;
            yield return null;
            Require(returned, "CloseTouchSession(true) must invoke return callback.");
        }
        finally
        {
            if (session != null) session.CloseTouchSession(false);
            if (Board.Instance != null) UnityEngine.Object.Destroy(Board.Instance.gameObject);
            Board.Instance = null;
            GameAPP.board = null;
            GameAPP.theGameStatus = prevStatus;
        }
    }
}
