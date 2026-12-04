using System;
using System.Collections;
using System.Linq;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class M16ModeMenuEntry : MonoBehaviour
{
    public enum Mode { Fruit, Zuma, Jigsaw, Minesweeper, Bejeweled, Game2048, Snake, Scratch, AutoChess }

    private static readonly string[] Labels =
    {
        "水果切割", "祖玛", "拼图", "扫雷", "消消乐", "2048", "贪吃蛇", "刮刮卡", "自走棋"
    };
    private bool releaseOnDestroy;

    public static void Attach(GameObject title)
    {
        if (title == null || title.GetComponent<M16ModeMenuEntry>() != null) return;
        var entry = title.AddComponent<M16ModeMenuEntry>();
        var button = EvolutionCardPanel.CreateToggle(title.transform, "小游戏", new Vector2(-24f, -524f), entry.Show);
        UISafeAreaAdapter.EnsureTouchTarget(button.targetGraphic);
    }

    private void Show()
    {
        if (GameAPP.board != null || !UIModalInput.CanReceive(this)) return;
        EvolutionCardPanel panel = null;
        panel = EvolutionCardPanel.Open(transform, "小游戏", new[] { "全部" },
            _ => Enumerable.Range(0, Labels.Length).ToList(), id => Labels[id], id =>
            {
                if (!panel.isActiveAndEnabled) return;
                panel.Close();
                StartCoroutine(OpenAfterRelease((Mode)id));
            }, _ => null, "没有可用的小游戏");
    }

    private IEnumerator OpenAfterRelease(Mode mode)
    {
        yield return null;
        if (GameAPP.board != null || !UIModalInput.CanReceive(this)) yield break;
        if (!TryGetComponent<BaseMenu>(out var owner))
            owner = gameObject.AddComponent<BaseMenu>();
        if (!TryLaunch(owner, mode, out _, out string error))
            Debug.LogWarning($"无法打开{Labels[(int)mode]}：{error}");
    }

    public static bool TryLaunch(BaseMenu owner, Mode mode, out Action close, out string error)
    {
        close = null;
        if (owner == null || owner.transform.parent == null || !owner.isActiveAndEnabled
            || GameAPP.board != null || !UIModalInput.CanReceive(owner) || !Enum.IsDefined(typeof(Mode), mode))
        {
            error = "模式入口尚未就绪。";
            return false;
        }
        GameAPP.OnModeChanging();

        if (mode == Mode.Scratch)
        {
            var asset = Resources.Load<GameObject>("ui/prefabs/ScratchOffMenu");
            var menu = owner.PushPrefab(asset);
            if (menu == null)
            {
                error = "刮刮卡界面资源不可用。";
                return false;
            }
            menu.gameObject.AddComponent<M16ModeMenuEntry>().releaseOnDestroy = true;
            close = () => { if (menu != null && menu.isActiveAndEnabled) menu.PopMenu(); };
            error = null;
            return true;
        }

        var canvas = owner.transform.parent;
        Action restore = () =>
        {
            if (owner != null) owner.gameObject.SetActive(true);
            ModeResourceCleanup.Request();
        };
        bool started;
        switch (mode)
        {
            case Mode.Fruit:
            case Mode.Zuma:
            case Mode.Jigsaw:
                var arcadeMode = mode == Mode.Fruit ? M16ArcadeMode.Fruit
                    : mode == Mode.Zuma ? M16ArcadeMode.Zuma : M16ArcadeMode.Jigsaw;
                started = M16ArcadeGestureSession.TryOpen(arcadeMode, canvas, restore, out var arcade, out error);
                if (started) close = () => { if (arcade != null) arcade.Close(); };
                break;
            case Mode.AutoChess:
                started = M16BoardPreview.TryOpen(SceneType.Day, canvas, restore, out var preview, out error);
                if (started)
                {
                    try
                    {
                        var level = new GameLevel.AutoChessLevel();
                        var chessBoard = preview.GetComponent<Board>();
                        level.OnBoardAwake(chessBoard);
                        level.OnBoardStart(chessBoard);
                        if (AutoChess.AutoChessSaveSystem.Instance != null && AutoChess.AutoChessSaveSystem.Instance.HasAutoSave())
                            AutoChess.AutoChessSaveSystem.Instance.LoadAutoSave();
                        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
                        close = () => { if (preview != null) preview.Close(); };
                    }
                    catch (Exception exception)
                    {
                        preview.Close();
                        started = false;
                        error = $"自走棋场景启动失败：{exception.Message}";
                    }
                }
                break;
            default:
                var gridMode = mode switch
                {
                    Mode.Minesweeper => M16GridMode.Minesweeper,
                    Mode.Bejeweled => M16GridMode.Bejeweled,
                    Mode.Game2048 => M16GridMode.Game2048,
                    _ => M16GridMode.Snake
                };
                started = M16GridGestureSession.TryOpen(gridMode, canvas, restore, out var grid, out error);
                if (started) close = () => { if (grid != null) grid.Close(); };
                break;
        }
        if (started) owner.gameObject.SetActive(false);
        return started;
    }

    private void OnDestroy()
    {
        if (releaseOnDestroy) ModeResourceCleanup.Request();
    }
}
