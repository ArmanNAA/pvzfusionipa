using System;
using UnityEngine;
using SceneCatalog = GameLevel.Scene.SceneManager;

/// <summary>Owns a staged board preview, its back control, and restored camera state.</summary>
public sealed class M16BoardPreview : MonoBehaviour
{
    private Action onReturn;
    private GameObject back;
    private Camera cameraView;
    private Vector3 cameraPosition;
    private float cameraSize;
    private bool cameraOrthographic;
    private (int Status, int Type, int Level) previousGame;
    private bool closed;

    public static bool TryOpen(SceneType type, Transform canvas, Action restore, out M16BoardPreview preview,
        out string error)
    {
        preview = null;
        if (canvas == null || GameAPP.board != null)
        {
            error = "棋盘预览入口尚未就绪。";
            return false;
        }
        var previous = (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel);
        var camera = Camera.main;
        var position = camera != null ? camera.transform.position : Vector3.zero;
        var size = camera != null ? camera.orthographicSize : 0f;
        var ortho = camera != null && camera.orthographic;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InInterlude;
        GameAPP.theBoardType = -1;
        GameAPP.theBoardLevel = -1;
        if (!SceneCatalog.TryCreateBoard(type, out var board, out error))
        {
            (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel) = previous;
            return false;
        }

        preview = board.gameObject.AddComponent<M16BoardPreview>();
        preview.previousGame = previous;
        preview.cameraView = camera;
        preview.cameraPosition = position;
        preview.cameraSize = size;
        preview.cameraOrthographic = ortho;
        preview.onReturn = restore;
        var instance = preview;
        var button = EvolutionCardPanel.CreateToggle(canvas, "返回", new Vector2(-24f, -24f), instance.Close);
        UISafeAreaAdapter.EnsureTouchTarget(button.targetGraphic);
        preview.back = button.gameObject;
        return true;
    }

    public void Close()
    {
        if (closed) return;
        if (AutoChess.AutoChessSaveSystem.Instance is { IsAutoSaveEnabled: true } autoSave)
            autoSave.AutoSaveGame();
        Restore();
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void Restore()
    {
        if (closed) return;
        closed = true;
        if (back != null)
        {
            back.SetActive(false);
            Destroy(back);
        }
        if (GameAPP.board == gameObject || GameAPP.board == null)
        {
            (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel) = previousGame;
            if (cameraView != null)
            {
                cameraView.transform.position = cameraPosition;
                cameraView.orthographicSize = cameraSize;
                cameraView.orthographic = cameraOrthographic;
            }
        }
        onReturn?.Invoke();
        onReturn = null;
    }

    private void OnDestroy() => Restore();
}
