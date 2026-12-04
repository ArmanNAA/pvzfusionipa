using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameLevel;
using GameLevel.EventNodes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class Port41Round24PersistenceTests
{
    public static void Run()
    {
        var levels = Resources.LoadAll<TextAsset>("izleveldata");
        Require(levels.Length == 92, $"expected 92 authored IZ levels, got {levels.Length}");
        var ids = new HashSet<int>();
        foreach (var asset in levels)
        {
            Require(LevelLoader.TryRead(asset.text, asset.name, LevelSource.IZ, out var entry, out string error),
                $"{asset.name}: {error}");
            Require(ids.Add(entry.LevelNumber) && entry.Data.PreselectCards_zombie.Count > 0,
                $"{asset.name} has a unique ID and authored zombie cards");
        }

        var old = JsonUtility.FromJson<PoolEndless>(
            "{\"plant\":[2,2,0,0],\"boardData\":[1,525,3],\"maxRound\":2}");
        Require(old.wave == 0 && old.boardData[1] == 525 && old.boardData[2] == 3,
            "legacy three-slot pool saves resume at the start of the saved round");
        var fixture = CreateCustomGraph().Copy();
        Require(fixture.nodes.Count == 3 && fixture.nodes[0] is OnGameStartNode
            && fixture.nodes[1] is WaitNode && fixture.nodes[2] is GameWinNode && fixture.connections.Count == 2,
            "custom JSON preserves all managed node types and their edges");
        Debug.Log("[E27 persistence edit] 92 authored IZ decks, legacy PoolEndless and custom graph serialization verified");
    }

    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return VerifyPool(camera, input, capture);
        yield return VerifyIz(camera, input, capture);
        yield return VerifyLocalIz(camera, input, capture);
        yield return VerifyCustom(camera, input, capture);
        UIMgr.EnterMainMenu();
        yield return null;
    }

    private static IEnumerator VerifyPool(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        UIMgr.EnterMainMenu();
        yield return null;
        UIMgr.EnterGame((int)LevelType.Survival, 7);
        yield return StartCombat(camera, input);
        Board board = Board.Instance;
        Require(board.isEndless && board.roadNum == 6, "authored PoolEndless starts on a six-row pool");
        var pea = LiveDeckCard();
        Require(pea != null, "the current plant bank has a Peashooter");
        int plantCost = pea.theSeedCost;
        board.theSun = 800;
        yield return TapGraphic(camera, input, pea.GetComponent<Graphic>());
        yield return Tap(input, LawnPoint(camera, board, 2, 0));
        Require(HasPeashooter(board, 2, 0) && board.theSun == 800 - plantCost,
            "PoolEndless card tap places a real plant and spends sun");
        capture?.Invoke("r24-pool-endless-round-1");

        int startingRound = board.theCurrentSurvivalRound;
        int previousRound = startingRound;
        for (int i = 0; i < 2; i++)
        {
            board.theWave = board.theMaxWave;
            var last = board.createZombie.SetZombie(0, 0, 0, 7f)?.GetComponent<Zombie>();
            Require(last != null, "PoolEndless spawns the last zombie of a round");
            yield return null;
            last.Die(2);
            int next = previousRound + 1;
            yield return WaitFor(() => board.theCurrentSurvivalRound == next, $"PoolEndless round {next} after the last zombie");
            Require(board.theWave == 0 && !board.over && HasPeashooter(board, 2, 0),
                "next round retains plants and restarts wave/settlement state");
            yield return StartCombat(camera, input);
            previousRound = next;
        }

        board.theSun = 575;
        board.theWave = 3;
        board.SaveTheEndless();
        var checkpoint = EvolutionSaveProfiles.Current.LegacySaves().Load<PoolEndless>("poolEndless.json");
        Require(checkpoint.boardData[2] == startingRound + 2 && checkpoint.boardData[1] == 575 && checkpoint.wave == 3,
            "poolEndless.json stores the round, wave and sun");
        UIMgr.EnterMainMenu();
        yield return null;
        UIMgr.EnterGame((int)LevelType.Survival, 7);
        yield return WaitFor(() => Board.Instance != null && Board.Instance != board, "PoolEndless mounts a replacement board");
        Board resumed = Board.Instance;
        Require(resumed.theWave == 3 && resumed.theSun == 575 && resumed.theCurrentSurvivalRound == startingRound + 2
            && HasPeashooter(resumed, 2, 0), "PoolEndless restores the plant, sun, round and upcoming wave from disk");
        yield return StartCombat(camera, input);
        capture?.Invoke("r24-pool-endless-resumed");
        Debug.Log("[E27 pool] touch planting, two final-zombie transitions, and poolEndless.json reload verified");
    }

    private static IEnumerator VerifyIz(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        UIMgr.EnterMainMenu();
        yield return null;
        UIMgr.EnterIZEMenu();
        yield return WaitFor(() => Object.FindObjectOfType<IZMenu>() != null, "IZ mode menu opens");
        yield return null;
        var level = GameObject.Find("IZ 101")?.GetComponent<TheButton>();
        yield return TapGraphic(camera, input, level?.HitGraphic);
        yield return WaitFor(() => Board.Instance?.isIZ == true && Object.FindObjectOfType<InGameUI_IZ>() != null,
            "authored IZ 101 board and HUD open");
        Board board = Board.Instance;
        yield return WaitFor(() => board.GetComponentsInChildren<IZEBrains>().Length == board.roadNum,
            "one active authored brain per IZ row");
        var hud = Object.FindObjectOfType<InGameUI_IZ>();
        Require(hud.zombieCards.Select(card => card.theZombieType).SequenceEqual(new[] { 0, 1, 3 }),
            "IZ 101 displays exactly its JSON zombie deck");
        Require(board.theSun == 300 && board.config.redLineColumn == 3, "IZ applies authored sun and redline");
        var card = hud.zombieCards[0];
        int cost = card.theZombieCost;
        yield return TapGraphic(camera, input, card.GetComponent<Graphic>());
        yield return Tap(input, LawnPoint(camera, board, 3, 0));
        Require(board.theSun == 300 - cost && board.zombieArray.Any(go => go != null &&
            go.TryGetComponent<Zombie>(out var zombie) && zombie.theZombieRow == 0 && zombie.theZombieType == 0),
            "IZ touch card placement spends sun and spawns in the selected lane");
        capture?.Invoke("r24-iz-authored-brain-board");

        // Finish the remaining brain HP at once after testing actual touch-driven zombie deployment.
        foreach (var brain in board.GetComponentsInChildren<IZEBrains>()) brain.theHealth = 0;
        yield return WaitFor(() => board.over && board.GetComponentInChildren<PrizeMgr>() != null,
            "clearing every brain spawns the settlement trophy");
        yield return new WaitForSeconds(1.2f);
        var trophy = board.GetComponentInChildren<PrizeMgr>().GetComponent<Collider2D>();
        Require(trophy != null, "native brain-clear trophy has a world hitbox");
        yield return Tap(input, (Vector2)camera.WorldToScreenPoint(trophy.bounds.center));
        yield return WaitFor(() => GameAPP.gameLevelCompleted.Length > 101 && GameAPP.gameLevelCompleted[101],
            "tapping the trophy records the IZ completion");
        capture?.Invoke("r24-iz-settlement");
        yield return WaitFor(() => Board.Instance == null, "IZ trophy settlement exits the board");
        Debug.Log("[E27 IZ] authored menu and deck, touch placement, brain-clear and touch trophy verified");
    }

    private static IEnumerator VerifyLocalIz(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        var store = EvolutionSaveProfiles.Current.LegacySaves();
        var fixture = new IZData
        {
            sceneType = SceneType.IZDay,
            theSun = 250,
            redlineColumn = 2,
            zombietTypes = new List<ZombieType> { (ZombieType)0 },
            plants = new List<SavePlantData>
            {
                new SavePlantData { thePlantType = MixData.PlantType.Peashooter, thePlantColumn = 1, thePlantRow = 4 }
            }
        };
        Require(store.TrySave("CustomIZ.json", fixture), "test profile saves a local custom IZ layout");
        UIMgr.EnterMainMenu();
        yield return null;
        UIMgr.EnterIZEMenu();
        yield return WaitFor(() => GameObject.Find("IZ 10000") != null, "IZ menu exposes the local custom puzzle");
        var local = GameObject.Find("IZ 10000").GetComponent<TheButton>();
        yield return TapGraphic(camera, input, local?.HitGraphic);
        yield return WaitFor(() => Board.Instance?.isIZ == true && GameAPP.theBoardLevel == 10000,
            "custom IZ touch launch opens the saved puzzle");
        var board = Board.Instance;
        Require(board.theSun == 250 && board.config.redLineColumn == 2 && HasPeashooter(board, 1, 4),
            "custom IZ restores authored plants, sun and placement line");
        capture?.Invoke("r24-iz-local-puzzle");
        Debug.Log("[E27 custom IZ] local atomic JSON, menu touch and authored placement verified");
    }

    private static IEnumerator VerifyCustom(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        UIMgr.EnterMainMenu();
        yield return null;
        var title = Object.FindObjectOfType<MainMenu>();
        Require(title != null, "title menu is available");
        title.EnterNormalMenu("CustomMenu");
        yield return WaitFor(() => Object.FindObjectOfType<CustomMenu>() != null, "authored custom level editor opens");
        var menu = Object.FindObjectOfType<CustomMenu>();
        menu.levelNumberInput.text = "42424";
        menu.nameInput.text = "E27 自定义事件";
        menu.sunInput.text = "444";
        menu.waveInput.text = "3";
        menu.LevelData.sceneType = SceneType.Pool;
        menu.LevelData.SpawnZombies = new List<ZombieType> { (ZombieType)0 };
        var graph = CreateCustomGraph();
        var eventPage = menu.GetComponentInChildren<CustomMenuPage_event>(true);
        Require(eventPage?.nodeEditor != null, "authored custom editor includes the EventNodes page");
        eventPage.nodeEditor.Initialize(graph);
        Require(ReferenceEquals(eventPage.nodeEditor.graph, graph) && eventPage.nodeEditor.nodeUIs.Count == 3,
            "the authored event editor displays the supplied graph");
        capture?.Invoke("r24-custom-level-editor");

        var buttons = menu.transform.Find("LowerButtons");
        yield return TapGraphic(camera, input, buttons?.Find("Export")?.GetComponent<UIButton>()?.HitGraphic);
        yield return TapGraphic(camera, input, buttons?.Find("Levels")?.GetComponent<UIButton>()?.HitGraphic);
        yield return WaitFor(() => Object.FindObjectsOfType<CustomButton_enterGame>().Any(button =>
            button.levelData?.LevelNumber == 42424), "the offline chooser loads the exported custom graph from disk");
        var saved = Object.FindObjectsOfType<CustomButton_enterGame>().Single(button => button.levelData?.LevelNumber == 42424);
        var reloaded = saved.serializedLevel?.eventNodeGraph;
        Require(reloaded?.nodes.Count == 3 && reloaded.connections.Count == 2,
            $"exported custom level must retain three managed nodes and two edges in {LevelConstants.LevelFolderPath}");
        Debug.Log($"[E27 custom data] {reloaded.nodes.Count} nodes and {reloaded.connections.Count} edges reloaded from the isolated profile");
        capture?.Invoke("r24-custom-saved-level");
        yield return TapGraphic(camera, input, saved.HitGraphic);
        yield return WaitFor(() => Board.Instance != null && GameAPP.theBoardLevel == 42424,
            "the authored level tile enters the saved custom level");
        Board board = Board.Instance;
        yield return WaitFor(() => board.GetComponent<EventNodeManager>() != null, "custom board completes level startup");
        string actual = $"scene={board.SceneLayout?.Type}, rows={board.roadNum}, sun={board.theSun}, waves={board.theMaxWave}";
        Require(board.SceneLayout?.Type == SceneType.Pool && board.roadNum == 6 && board.theSun == 444 && board.theMaxWave == 3,
            $"expected custom Pool, 6 rows, 444 sun and 3 waves, got {actual}");
        Debug.Log($"[E27 custom board] {actual}");
        yield return StartCombat(camera, input, requireCombatSpawn: false);
        var runtime = board.GetComponent<EventNodeManager>()?.currentGraph?.Runtime;
        Require(runtime != null && runtime.IsActive, "a board-owned event runtime is active");
        yield return WaitFor(() => board.over && board.GetComponentInChildren<PrizeMgr>() != null,
            "OnGameStart, Wait and GameWin run through the actual battle intro");
        capture?.Invoke("r24-custom-event-settlement");
        float settledAt = Time.time + 1.2f;
        yield return WaitFor(() => Time.time >= settledAt, "event reward settles on the lawn");
        var award = board.GetComponentInChildren<PrizeMgr>().GetComponent<Collider2D>();
        Require(award != null, "the event victory has a native trophy hitbox");
        yield return Tap(input, (Vector2)camera.WorldToScreenPoint(award.bounds.center));
        yield return WaitFor(() => !runtime.IsActive && Board.Instance == null
            && Object.FindObjectOfType<CustomLevelMenu>() != null,
            "trophy touch returns to the custom chooser and disposes the runtime");
        Debug.Log("[E27 custom] authored export and chooser, 6-row pool, asynchronous graph victory, trophy touch and runtime disposal verified");
    }

    private static EventNodeGraph CreateCustomGraph()
    {
        var graph = new EventNodeGraph();
        var start = graph.AddNode<OnGameStartNode>(Vector2.zero);
        var wait = graph.AddNode<WaitNode>(Vector2.one);
        var win = graph.AddNode<GameWinNode>(2f * Vector2.one);
        wait.duration = .4f;
        graph.Connect(start.nodeId, "完成", wait.nodeId, wait.trigger_PortName);
        graph.Connect(wait.nodeId, wait.output_PortName, win.nodeId, "trigger");
        return graph;
    }

    private static IEnumerator StartCombat(Camera camera, Port41Round20TouchInput input, bool requireCombatSpawn = true)
    {
        yield return WaitFor(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting
            || GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame, "battle intro completes");
        if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting)
        {
            var hud = InGameUIMgr.Instance;
            Require(hud != null && hud.CreateAndAddCard((int)MixData.PlantType.Peashooter, quick: true) != null,
                "authored plant bank can hold a starting card");
            yield return null;
            var start = hud.GetComponentsInChildren<Graphic>(true).FirstOrDefault(g =>
                g.name == "StartGameButton" && g.isActiveAndEnabled);
            yield return TapGraphic(camera, input, start);
            yield return WaitFor(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame, "real Start button starts combat");
        }
        if (requireCombatSpawn) yield return WaitFor(() => LiveDeckCard() != null, "real bank card is enabled");
    }

    private static CardUI LiveDeckCard() =>
        InGameUIMgr.Instance?.GetComponentsInChildren<CardUI>().FirstOrDefault(card =>
            card.theSeedType == (int)MixData.PlantType.Peashooter && card.isActiveAndEnabled);

    private static bool HasPeashooter(Board board, int column, int row) =>
        board.plantArray.Any(go => go != null && go.TryGetComponent<Plant>(out var plant)
            && plant.thePlantType == (int)MixData.PlantType.Peashooter && plant.thePlantColumn == column
            && plant.thePlantRow == row);

    private static Vector2 LawnPoint(Camera camera, Board board, int col, int row)
    {
        Vector2 point = board.SceneLayout?.VisualCellCenter(col, row)
            ?? new Vector2(Mouse.Instance.GetBoxXFromColumn(col), Mouse.Instance.GetBoxYFromRow(row) + .6f);
        return camera.WorldToScreenPoint(point);
    }

    private static IEnumerator TapGraphic(Camera camera, Port41Round20TouchInput input, Graphic surface)
    {
        Require(surface != null && surface.isActiveAndEnabled, "touch target exists on the authored canvas");
        Canvas.ForceUpdateCanvases();
        var eventCamera = surface.canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : camera;
        Vector2 point = RectTransformUtility.WorldToScreenPoint(eventCamera,
            surface.rectTransform.TransformPoint(surface.rectTransform.rect.center));
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
        var hit = hits.FirstOrDefault(result => result.module is GraphicRaycaster).gameObject;
        Require(hit != null && (hit == surface.gameObject || hit.transform.IsChildOf(surface.transform)),
            $"real EventSystem touch hits {surface.name}, got {hit?.name ?? "none"}");
        yield return Tap(input, point);
    }

    private static IEnumerator Tap(Port41Round20TouchInput input, Vector2 point)
    {
        try
        {
            input.Begin(point);
            yield return null;
            input.End(point);
            yield return null;
        }
        finally { input.Release(); }
        yield return null;
    }

    private static IEnumerator WaitFor(Func<bool> ready, string description)
    {
        float deadline = Time.realtimeSinceStartup + 12f;
        while (!ready() && Time.realtimeSinceStartup < deadline) yield return null;
        Require(ready(), description);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("[E27 persistence] " + message);
    }
}
