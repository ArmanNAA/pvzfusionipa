using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum M16ArcadeMode { Fruit, Zuma, Jigsaw }

/// <summary>Owns the authored playfield, HUD and transient camera state for a touch session.</summary>
public sealed class M16ArcadeGestureSession : MonoBehaviour
{
    public static M16ArcadeGestureSession Current { get; private set; }
    public FruitBlade Fruit { get; private set; }
    public ZumaShooter Shooter { get; private set; }
    private GameObject zumaWorld;
    private SpriteRenderer zumaBackground;
    private Sprite zumaBackdropSprite;
    public JigsawManager Jigsaw { get; private set; }
    public Board Lawn { get; private set; }

    private Camera view;
    private Vector3 lastCameraPosition;
    private float lastCameraSize;
    private bool lastProjection;
    private (int status, int type, int level) lastGame;
    private float lastTimeScale;
    private Transform menuCanvas;
    private GameObject hud;
    private GameObject help;
    private GameObject zumaQuit;
    private string helpResource;
    private Rect bounds;
    private TMP_Text scoreLabel;
    private int startingScore;
    private int shownScore = int.MinValue;
    private bool disposed;
    private Action onReturn;

    public static bool TryOpen(M16ArcadeMode mode, Transform menuCanvas, Action onReturn,
        out M16ArcadeGestureSession session, out string error)
    {
        session = null;
        if (Current != null || GameAPP.board != null || menuCanvas == null || Camera.main == null)
        {
            error = "请先退出当前关卡并返回主菜单。";
            return false;
        }

        var root = new GameObject("Arcade playfield");
        var owner = root.AddComponent<M16ArcadeGestureSession>();
        owner.onReturn = onReturn;
        owner.CaptureState(menuCanvas);
        Current = owner;
        try
        {
            GameAPP.OnModeChanging();
            GameAPP.theBoardType = (int)LevelType.Challenge;
            GameAPP.theBoardLevel = -1;
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
            Time.timeScale = Mathf.Max(0.01f, ResumeTimeScale(owner.lastTimeScale));
            owner.LoadPlayfield(mode);
            session = owner;
            error = null;
            return true;
        }
        catch (Exception exception)
        {
            owner.Dispose();
            root.SetActive(false);
            Destroy(root);
            error = $"小游戏资源装载失败：{exception.Message}";
            return false;
        }
    }

    private static float ResumeTimeScale(float speed) => speed > 0f ? speed : 1f;

    private void CaptureState(Transform canvas)
    {
        menuCanvas = canvas;
        view = Camera.main;
        lastCameraPosition = view.transform.position;
        lastCameraSize = view.orthographicSize;
        lastProjection = view.orthographic;
        lastGame = (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel);
        lastTimeScale = Time.timeScale;
    }

    private GameObject ReadPrefab(string path, Transform parent)
    {
        var prefab = Resources.Load<GameObject>(path);
        if (prefab == null) throw new InvalidOperationException(path);
        return Instantiate(prefab, parent, false);
    }

    private void LoadPlayfield(M16ArcadeMode mode)
    {
        if (mode == M16ArcadeMode.Zuma)
        {
            var world = zumaWorld = ReadPrefab("zuma/background/Background", transform);
            GameAPP.board = world;
            GameAPP.theBoardLevel = (int)ChallengeLevel.ZumaGame;
            Shooter = world.GetComponentInChildren<ZumaShooter>(true);
            if (Shooter == null) throw new InvalidOperationException("缺少祖玛发射台。");
            var art = world.transform.Find("Sprites/bg")?.GetComponent<SpriteRenderer>();
            if (art != null)
            {
                bounds = Rect.MinMaxRect(art.bounds.min.x, art.bounds.min.y, art.bounds.max.x, art.bounds.max.y);
                if (art.sprite != null && !art.sprite.packed && art.sprite.texture != null)
                {
                    // Only the foliage edge repeats. The playable track is drawn once.
                    Rect foliage = art.sprite.rect;
                    foliage.width = Mathf.Max(1f, Mathf.Floor(foliage.width * 0.1f));
                    zumaBackdropSprite = Sprite.Create(art.sprite.texture, foliage, new Vector2(0.5f, 0.5f),
                        art.sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    zumaBackground = new GameObject("Zuma background", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                    zumaBackground.transform.SetParent(transform, false);
                    zumaBackground.sprite = zumaBackdropSprite;
                    zumaBackground.sharedMaterial = art.sharedMaterial;
                    zumaBackground.drawMode = SpriteDrawMode.Tiled;
                    zumaBackground.sortingLayerID = art.sortingLayerID;
                    zumaBackground.sortingOrder = art.sortingOrder - 1;
                    zumaBackground.color = art.color * new Color(0.35f, 0.46f, 0.5f, 1f);
                    zumaBackground.transform.position = art.transform.position;
                }
            }
            if (bounds.width <= 0f || bounds.height <= 0f) bounds = new Rect(-9f, -5f, 18f, 10f);
            MountZumaHud();
            return;
        }

        if (!GameLevel.Scene.SceneManager.TryCreateBoard(SceneType.Day, out var lawn, out string error))
            throw new InvalidOperationException(error);
        Lawn = lawn;
        lawn.transform.SetParent(transform, true);
        var lawnInput = lawn.GetComponent<Mouse>();
        if (lawnInput != null) lawnInput.enabled = false;
        if (view.TryGetComponent<BoardViewportController>(out var viewport)) viewport.enabled = false;
        bounds = lawn.SceneLayout.Bounds;

        if (mode == M16ArcadeMode.Fruit)
        {
            var world = ReadPrefab("fruitninja/NinjaManager", lawn.transform);
            Fruit = world.GetComponentInChildren<FruitBlade>(true);
            if (Fruit == null) throw new InvalidOperationException("缺少滑动轨迹组件。");
            Fruit.SetPlayBounds(bounds);
            helpResource = "ui/prefabs/FruitNinjaMenu";
        }
        else
        {
            Jigsaw = gameObject.AddComponent<JigsawManager>();
            float left = bounds.xMin + 0.35f;
            float trayBottom = bounds.yMax + 0.2f;
            for (int index = 0; index < 3; ++index)
            {
                var clip = ReadPrefab("jigsaw/JigSawClip", transform).GetComponent<JigsawClip>();
                if (clip == null) throw new InvalidOperationException("缺少拼图块组件。");
                clip.theColumn = -1;
                clip.theRow = -1;
                clip.jigsawType = (JigsawType)(2 + index % 6);
                clip.RefreshPreview();
                clip.transform.localScale *= 0.68f;
                var sprite = clip.GetComponentInChildren<SpriteRenderer>();
                Bounds art = sprite != null ? sprite.bounds : new Bounds(clip.transform.position, new Vector3(1.6f, 1.4f, 0f));
                var origin = clip.transform.position;
                origin.x += left - art.min.x;
                float topLimit = IOSDisplayAdapter.BattleOrthoSize - .28f;
                origin.y += Mathf.Min(trayBottom, topLimit - art.size.y) - art.min.y;
                origin.z = -1f;
                clip.transform.position = origin;
                left += Mathf.Max(0.1f, art.size.x) + 0.24f;
            }
            helpResource = "ui/prefabs/JigsawHelpMenu";
        }
        MountControls();
    }

    private void MountControls()
    {
        var root = EvolutionCardPanel.MakeRect("Arcade controls", menuCanvas);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        hud = root.gameObject;
        AddButton(root, "返回", new Vector2(-24f, -24f), Close);
        AddButton(root, "说明", new Vector2(-260f, -24f), ShowHelp);
        if (Fruit != null && Lawn != null)
        {
            startingScore = Mathf.FloorToInt(Lawn.thePoints);
            var label = EvolutionCardPanel.MakeRect("Fruit score", root);
            label.anchorMin = label.anchorMax = new Vector2(0f, 1f);
            label.pivot = new Vector2(0f, 1f);
            label.anchoredPosition = new Vector2(24f, -24f);
            label.sizeDelta = new Vector2(240f, 60f);
            var background = label.gameObject.AddComponent<Image>();
            background.color = new Color(.10f, .20f, .08f, .86f);
            background.raycastTarget = false;
            var text = EvolutionCardPanel.MakeRect("Score value", label);
            InGameHudControls.Stretch(text);
            scoreLabel = EvolutionCardPanel.MakeText(text, "得分 0", 32f, Color.white, TextAlignmentOptions.Center);
        }
        UISafeAreaAdapter.Attach(hud);
    }

    private void MountZumaHud()
    {
        hud = ReadPrefab("ui/prefabs/ZumaUI", menuCanvas);
        if (hud.TryGetComponent<UIModalInput>(out var overlayModal)) overlayModal.enabled = false;
        UISafeAreaAdapter.Attach(hud);
        foreach (var control in hud.GetComponentsInChildren<ZumaBtn>(true))
        {
            var graphic = control.GetComponent<Graphic>();
            if (graphic == null) continue;
            // The canvas Button handles both mouse and touch. The legacy collider
            // called a second, conflicting action on mouse release.
            foreach (var collider in control.GetComponents<Collider2D>()) collider.enabled = false;
            if (control.btnType != 0)
            {
                zumaQuit = control.gameObject;
                if (control.transform is RectTransform quitRect)
                    quitRect.anchoredPosition += Vector2.down * 16f;
            }
            var button = control.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            button.onClick.AddListener(() =>
            {
                if (!UIModalInput.CanReceive(button)) return;
                if (control.btnType == 0) TogglePause(control);
                else Close();
            });
            UISafeAreaAdapter.EnsureTouchTarget(graphic);
        }
    }

    private void TogglePause(ZumaBtn control)
    {
        bool paused = GameAPP.theGameStatus != (int)GameAPP.GameStatus.Pause;
        Shooter.CancelAim();
        GameAPP.theGameStatus = (int)(paused ? GameAPP.GameStatus.Pause : GameAPP.GameStatus.InGame);
        Time.timeScale = paused ? 0f : ResumeTimeScale(lastTimeScale);
        if (zumaQuit != null) zumaQuit.SetActive(paused);
        foreach (var text in control.GetComponentsInChildren<TMP_Text>())
            text.text = paused ? "继续" : "暂停";
    }

    private static void AddButton(Transform parent, string title, Vector2 offset, Action action)
    {
        var button = EvolutionCardPanel.CreateToggle(parent, title, offset, () => action());
        UISafeAreaAdapter.EnsureTouchTarget(button.targetGraphic);
    }

    public void ShowHelp()
    {
        if (disposed || help != null || helpResource == null || UIModalInput.BlocksWorldInput) return;
        help = ReadPrefab(helpResource, menuCanvas);
        UISafeAreaAdapter.Attach(help);
        UIModalInput.Attach(help);
        AddButton(help.transform, "返回游戏", new Vector2(-24f, -24f), CloseHelp);
    }

    public void CloseHelp()
    {
        if (help == null) return;
        help.SetActive(false);
        Destroy(help);
        help = null;
    }

    private void LateUpdate()
    {
        if (disposed || view == null || bounds.width <= 0f) return;
        if (Lawn != null && (Fruit != null || Jigsaw != null))
        {
            view.orthographic = true;
            view.orthographicSize = IOSDisplayAdapter.BattleOrthoSize;
            if (BoardViewportController.TryGetBattleCameraPosition(view, out var battlePosition)) view.transform.position = battlePosition;
            else view.transform.position = new Vector3(1f, 0f, view.transform.position.z);
            int score = Fruit != null
                ? Mathf.Max(0, Mathf.FloorToInt(Lawn.thePoints) - startingScore)
                : Mathf.Max(0, Lawn.theSun - startingScore);
            if (scoreLabel != null && score != shownScore)
            {
                shownScore = score;
                scoreLabel.text = $"得分 {score}";
            }
            return;
        }
        var layout = BoardViewportController.ComputeLayout(bounds, view.pixelRect, IOSDisplayAdapter.SafeArea, false);
        view.orthographic = true;
        view.orthographicSize = layout.HalfHeight * 1.05f;
        Vector3 position = view.transform.position;
        position.x = layout.HorizontalLimits.x;
        position.y = layout.CenterY;
        view.transform.position = position;
        if (zumaBackground != null)
        {
            zumaBackground.size = new Vector2(layout.WorldWidth * 1.06f, view.orthographicSize * 2.02f);
            zumaBackground.transform.position = new Vector3(position.x, position.y, zumaBackground.transform.position.z);
        }
    }

    internal static void ReleaseForModeChange()
    {
        var active = Current;
        if (active == null) return;
        active.onReturn = null;
        var go = active.gameObject;
        active.Dispose();
        if (go != null)
        {
            go.SetActive(false);
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }
    }

    public void Close()
    {
        if (disposed) return;
        var callback = onReturn;
        Dispose();
        gameObject.SetActive(false);
        Destroy(gameObject);
        callback?.Invoke();
    }

    private void Dispose()
    {
        if (disposed) return;
        disposed = true;
        onReturn = null;
        if (zumaBackdropSprite != null)
        {
            Destroy(zumaBackdropSprite);
            zumaBackdropSprite = null;
        }
        CloseHelp();
        if (hud != null)
        {
            hud.SetActive(false);
            Destroy(hud);
            hud = null;
        }
        if (Current != this) return;
        Current = null;
        if (zumaWorld != null && GameAPP.board == zumaWorld) GameAPP.board = null;
        if (Lawn != null && Board.Instance == Lawn) Board.Instance = null;
        if (Lawn != null && GameAPP.board == Lawn.gameObject) GameAPP.board = null;
        (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel) = lastGame;
        Time.timeScale = lastTimeScale;
        if (view != null)
        {
            view.orthographic = lastProjection;
            view.orthographicSize = lastCameraSize;
            view.transform.position = lastCameraPosition;
        }
        ModeResourceCleanup.Request();
    }

    private void OnDestroy() => Dispose();
}
