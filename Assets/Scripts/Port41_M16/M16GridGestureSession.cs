using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum M16GridMode { Minesweeper, Bejeweled, Game2048, Snake }

/// <summary>Mounts the staged grid controllers on an existing lawn and owns their gesture HUD.</summary>
[DisallowMultipleComponent]
public sealed class M16GridGestureSession : MonoBehaviour
{
    private static readonly string[] Titles = { "扫雷", "消消乐", "2048", "贪吃蛇" };

    private Camera cameraView;
    private Mouse lawnInput;
    private BoardViewportController viewport;
    private GameObject hud;
    private CanvasGroup hudInput;
    private Action onReturn;
    private (int Status, int Type, int Level) previousGame;
    private bool closed;
    private TextMeshProUGUI heading;
    private int displayedSun = -1;

    public Board Lawn { get; private set; }
    public M16GridMode Mode { get; private set; }
    public M16GridGestureSurface Surface { get; private set; }
    public MinesweeperManager Minesweeper { get; private set; }
    public BejeweledManager Bejeweled { get; private set; }
    public Game2048Manager Game2048 { get; private set; }
    public SnakeManager Snake { get; private set; }

    internal bool AllowsInput => !closed && isActiveAndEnabled && Lawn != null && Lawn.isActiveAndEnabled
        && (Mode != M16GridMode.Bejeweled || !Lawn.droppedAwardOrOver)
        && Board.Instance == Lawn && M16WorldPointer.CanPlay && !TouchSkillRouter.ModalOpen;

    public static bool TryOpen(M16GridMode mode, Transform menuCanvas, Action onReturn,
        out M16GridGestureSession session, out string error)
    {
        session = null;
        var camera = Camera.main;
        if (camera == null || menuCanvas == null || (int)mode < 0 || (int)mode >= Titles.Length)
        {
            error = "小游戏视口未就绪。";
            return false;
        }
        if (GameAPP.board != null || Board.Instance != null)
        {
            error = "请先退出当前关卡。";
            return false;
        }

        var previous = (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel);
        GameAPP.OnModeChanging();
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
        GameAPP.theBoardType = (int)LevelType.Challenge;
        GameAPP.theBoardLevel = mode == M16GridMode.Bejeweled ? (int)ChallengeLevel.Bejeweled : -1;
        if (!GameLevel.Scene.SceneManager.TryCreateBoard(SceneType.Day, out var lawn, out error))
        {
            (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel) = previous;
            return false;
        }
        var controller = lawn.gameObject.AddComponent<M16GridGestureSession>();
        controller.Lawn = lawn;
        controller.Mode = mode;
        controller.cameraView = camera;
        controller.viewport = camera.GetComponent<BoardViewportController>();
        controller.previousGame = previous;
        controller.onReturn = onReturn;
        try
        {
            if (lawn.TryGetComponent(out controller.lawnInput)) controller.lawnInput.enabled = false;
            controller.BindMode();
            controller.BuildHud();
            session = controller;
            return true;
        }
        catch (Exception exception)
        {
            controller.Close(false);
            error = $"触控场景启动失败：{exception.Message}";
            return false;
        }
    }

    private void BindMode()
    {
        switch (Mode)
        {
            case M16GridMode.Minesweeper:
                Minesweeper = gameObject.AddComponent<MinesweeperManager>();
                Minesweeper.GenerateMinesweeper();
                if (Minesweeper.GetCell(0, 0) == null)
                    throw new InvalidOperationException("缺少扫雷格子预制体。");
                break;
            case M16GridMode.Bejeweled:
                Lawn.boardTag.isBejeweled = true;
                Lawn.boardTag.disableSelectCard = true;
                InitZombieList.InitZombie((int)LevelType.Challenge, (int)ChallengeLevel.Bejeweled);
                Bejeweled = gameObject.AddComponent<BejeweledManager>();
                Bejeweled.board = Lawn;
                Bejeweled.SetBejeweledPlant();
                break;
            case M16GridMode.Game2048:
                Lawn.boardTag.is2048 = true;
                Game2048 = gameObject.AddComponent<Game2048Manager>();
                Game2048.board = Lawn;
                break;
            case M16GridMode.Snake:
                Lawn.boardTag.isSnake = true;
                Snake = gameObject.AddComponent<SnakeManager>();
                Snake.board = Lawn;
                break;
        }
    }

    private void BuildHud()
    {
        hud = new GameObject("Grid touch controls", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 240;
        var scaler = hud.GetComponent<CanvasScaler>();
        IOSDisplayAdapter.ConfigureOverlayCanvas(scaler);
        var safe = EvolutionCardPanel.MakeRect("Safe grid controls", hud.transform);
        Stretch(safe);
        hudInput = safe.gameObject.AddComponent<CanvasGroup>();
        var layer = EvolutionCardPanel.MakeRect("Grid touch surface", safe);
        Stretch(layer);
        layer.gameObject.AddComponent<Image>().color = Color.clear;
        Surface = layer.gameObject.AddComponent<M16GridGestureSurface>();
        Surface.Bind(this);
        var title = EvolutionCardPanel.MakeRect("Mode name", safe);
        title.anchorMin = title.anchorMax = new Vector2(0, 1);
        title.pivot = new Vector2(0, 1);
        title.anchoredPosition = new Vector2(24, -20);
        title.sizeDelta = new Vector2(370, 64);
        heading = EvolutionCardPanel.MakeText(title, Titles[(int)Mode], 40, Color.white, TextAlignmentOptions.Left);
        var close = EvolutionCardPanel.CreateToggle(safe, "返回", new Vector2(-24, -22), () =>
        {
            if (AllowsInput) Close();
        });
        UISafeAreaAdapter.Attach(safe.gameObject);
        UISafeAreaAdapter.EnsureTouchTarget(close.targetGraphic);
        SetHudVisible(AllowsInput);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    internal bool TryCell(Vector2 position, out int column, out int row)
    {
        column = row = -1;
        var safe = IOSDisplayAdapter.SafeArea;
        return (safe.width <= 0 || safe.height <= 0 || safe.Contains(position))
            && cameraView != null && viewport != null && viewport.TryScreenToCell(position, out column, out row)
            && (Mode != M16GridMode.Minesweeper || Minesweeper.GetCell(row, column) != null);
    }

    internal void PressCell(int column, int row, bool flag)
    {
        if (!AllowsInput || Minesweeper == null) return;
        var cell = Minesweeper.GetCell(row, column);
        if (cell == null) return;
        if (flag) cell.ToggleFlag();
        else Minesweeper.TapCell(cell);
    }

    internal void Swipe(int column, int row, M16SwipeDirection direction)
    {
        if (!AllowsInput) return;
        bool accepted = Mode switch
        {
            M16GridMode.Bejeweled => Bejeweled.SwipeAt(column, row, direction),
            M16GridMode.Game2048 => Game2048.Swipe(direction),
            M16GridMode.Snake => Snake.Swipe(direction),
            _ => false
        };
        if (accepted && Mode != M16GridMode.Bejeweled)
        {
            string arrow = direction switch
            {
                M16SwipeDirection.Up => "↑", M16SwipeDirection.Down => "↓",
                M16SwipeDirection.Left => "←", _ => "→"
            };
            heading.text = $"{Titles[(int)Mode]}  {arrow}";
        }
    }

    internal void ReleaseForModeChange()
    {
        if (closed) return;
        closed = true;
        onReturn = null;
        ReleaseHud();
    }

    public void Close() => Close(true);

    private void Close(bool returnToMenu)
    {
        if (closed) return;
        closed = true;
        ReleaseHud();
        RestoreGameStatus();
        gameObject.SetActive(false);
        Destroy(gameObject);
        var callback = onReturn;
        onReturn = null;
        if (returnToMenu) callback?.Invoke();
    }

    private void RestoreGameStatus()
    {
        if (Board.Instance == Lawn || Board.Instance == null
            && GameAPP.theBoardType == (int)LevelType.Challenge && GameAPP.theBoardLevel == (Mode == M16GridMode.Bejeweled ? (int)ChallengeLevel.Bejeweled : -1))
            (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel) = previousGame;
    }

    private void ReleaseHud()
    {
        if (Surface != null) Surface.Cancel();
        if (hud == null) return;
        hud.SetActive(false);
        Destroy(hud);
        hud = null;
    }

    private void Update()
    {
        SetHudVisible(AllowsInput);
        if (Bejeweled != null && Lawn != null && Lawn.droppedAwardOrOver && lawnInput != null)
            lawnInput.enabled = true;
        if (Bejeweled != null && heading != null && Lawn != null && displayedSun != Lawn.theSun)
        {
            displayedSun = Lawn.theSun;
            heading.text = $"{Titles[(int)Mode]}  {displayedSun}";
        }
    }

    private void BlockHud()
    {
        SetHudVisible(false);
        if (Surface != null) Surface.Cancel();
    }

    private void SetHudVisible(bool visible)
    {
        if (hudInput == null) return;
        hudInput.alpha = visible ? 1f : 0f;
        hudInput.interactable = visible;
        hudInput.blocksRaycasts = visible;
    }

    private void OnEnable() => UIModalInput.WorldInputBlocked += BlockHud;

    private void OnDisable()
    {
        UIModalInput.WorldInputBlocked -= BlockHud;
        BlockHud();
    }

    private void OnDestroy()
    {
        ReleaseHud();
        if (!closed) RestoreGameStatus();
        onReturn = null;
    }
}
