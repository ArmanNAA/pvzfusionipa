using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using PvZ_Fusion_Evolution.MaLiang;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PlantType = MixData.PlantType;

public class MaLiangMenu : BaseMenu
{
    public RectTransform sheet;
    public MaLiangDrawSurface drawingSurface;
    public TextMeshProUGUI brushLabel;
    public TextMeshProUGUI drawingHint;
    public Button[] colorButtons;
    public Button parseButton;
    public MaLiangColorPicker colorPicker;
    public MaLiangGrid grid;
    public TextMeshProUGUI gridLabel;
    public Button[] toolButtons;
    public Button[] brushButtons;
    public Button undoButton;
    public Button redoButton;

    private static readonly string[] ToolNames = { "铅笔", "橡皮", "直线", "矩形", "填充", "取色", "椭圆" };
    private MaLiangRecognitionResult parsedResult;
    private int resultRevision = -1;
    private int displayedRevision = -1;
    private Board pausedBoard;
    private float resumeTimeScale;
    private Coroutine pendingParse;

    public event Action<Sprite> OnDrawingSubmitted;
    public event Action<MaLiangRecognitionResult> OnParsed;
    public bool DrawingOnly { get; private set; }
    public bool LastDetectionUsedVision { get; private set; }
    public bool LastDetectionUsedCoreML { get; private set; }
    public static MaLiangMenu Instance { get; private set; }
    public override bool Interactable { get; set; }
    public MaLiangRecognitionResult Result => resultRevision == Surface?.Drawing?.Revision ? parsedResult : null;
    public MaLiangDrawSurface Surface => drawingSurface;
    public PlantType? TargetPlantType { get; set; }
    public ZombieType? TargetZombieType { get; set; }

    protected override void Awake()
    {
        base.Awake();
        Instance = this;
        if (Surface != null) Surface.OnColorPicked += UpdatePicker;
        if (colorPicker != null) colorPicker.OnChanged += ApplyColor;
    }

    private void Start()
    {
        if (!DrawingOnly)
            MaLiangLocalRequest.WarmUpCoreMLAsync();
        if (Surface?.Drawing != null) UpdatePicker(Surface.Drawing.Color);
        if (grid != null) grid.enabled = false;
        RefreshGridLabel();
        RefreshBrushLabel();
        UpdateHistory();
    }

    protected override void OnDestroy()
    {
        ResumeBattle();
        if (Surface != null) Surface.OnColorPicked -= UpdatePicker;
        if (colorPicker != null) colorPicker.OnChanged -= ApplyColor;
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }

    internal void PauseBattle(Board board)
    {
        if (board == null || pausedBoard != null || GameAPP.board != board.gameObject
            || GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame)
            return;
        pausedBoard = board;
        resumeTimeScale = Time.timeScale;
        AnimateDuringPause(this);
        Time.timeScale = 0f;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.Pause;
    }

    private void ResumeBattle()
    {
        var board = pausedBoard;
        pausedBoard = null;
        if (board == null || GameAPP.board != board.gameObject || GameAPP.theGameStatus != (int)GameAPP.GameStatus.Pause)
            return;
        Time.timeScale = resumeTimeScale > 0f ? resumeTimeScale : Mathf.Max(0.1f, GameAPP.gameSpeed);
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
    }

    private void OnDisable()
    {
        Surface?.EndStroke();
        if (pendingParse == null) return;
        StopCoroutine(pendingParse);
        FinishPendingParse();
    }

    private void FinishPendingParse()
    {
        pendingParse = null;
        if (parseButton != null) parseButton.interactable = true;
    }

    public override void OnExit()
    {
        Surface?.EndStroke();
        ResumeBattle();
    }

    public override void OnHide() => Surface?.EndStroke();

    public void ClearDrawing()
    {
        if (Surface?.Drawing == null) return;
        Surface.EndStroke();
        Surface.Drawing.Clear();
        UpdateHistory();
    }

    // Ownership of both the sprite and texture transfers to the caller.
    public Sprite CreateSprite()
    {
        var drawing = Surface?.Drawing;
        if (drawing?.Texture == null) return null;
        int width = drawing.Texture.width;
        int height = drawing.Texture.height;
        Color32[] pixels = drawing.Texture.GetPixels32();
        int left = width, right = -1, bottom = height, top = -1, ink = 0;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (pixels[y * width + x].a < 16) continue;
            left = Math.Min(left, x);
            right = Math.Max(right, x);
            bottom = Math.Min(bottom, y);
            top = Math.Max(top, y);
            ink++;
        }

        int croppedWidth = right - left + 1, croppedHeight = top - bottom + 1;
        if (ink < 16 || croppedWidth < 4 || croppedHeight < 4) return null;
        var cropped = new Color32[croppedWidth * croppedHeight];
        for (int y = 0; y < croppedHeight; y++)
            Array.Copy(pixels, (y + bottom) * width + left, cropped, y * croppedWidth, croppedWidth);
        var texture = new Texture2D(croppedWidth, croppedHeight, TextureFormat.RGBA32, false)
        {
            name = "MaLiang drawing",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(cropped);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, croppedWidth, croppedHeight),
            new Vector2(0.5f, 0.2f), Mathf.Max(croppedWidth, croppedHeight) / 1.15f,
            0, SpriteMeshType.FullRect);
    }

    public void Parse()
    {
        if (pendingParse != null || !Interactable || !UIModalInput.CanReceive(this) || Surface?.Drawing == null) return;
        Surface.EndStroke();
        if (DrawingOnly)
        {
            Sprite sprite = OnDrawingSubmitted != null ? CreateSprite() : null;
            if (sprite == null)
            {
                SetHint("请先在画布上完成绘制");
                GameAPP.PlaySound(SoundType.Buzzer);
                return;
            }
            SubmitDrawing(sprite);
            PopMenu();
            return;
        }

        var readiness = MaLiangLocalRequest.WarmUpCoreMLAsync();
        if (!readiness.IsCompleted)
        {
            SetHint("正在准备离线识别…");
            if (parseButton != null) parseButton.interactable = false;
            pendingParse = StartCoroutine(ParseWhenReady(readiness, Surface.Drawing.Revision));
            return;
        }
        AnalyzeDrawing();
    }

    private IEnumerator ParseWhenReady(Task readiness, int revision)
    {
        // Let the preparation hint render before returning to the recognition call.
        yield return null;
        while (!readiness.IsCompleted) yield return null;
        FinishPendingParse();
        if (!Interactable || !UIModalInput.CanReceive(this) || Surface?.Drawing == null) yield break;
        if (Surface.Drawing.Revision != revision)
        {
            SetHint("画布已更新，请重新鉴定");
            yield break;
        }
        if (readiness.IsFaulted || readiness.IsCanceled)
        {
            if (readiness.IsFaulted) Debug.LogWarning(readiness.Exception);
            SetHint("离线识别准备失败，请重试");
            GameAPP.PlaySound(SoundType.Buzzer);
            yield break;
        }
        AnalyzeDrawing();
    }

    private void AnalyzeDrawing()
    {
        var drawing = Surface.Drawing;
        var texture = drawing.Texture;
        using var request = new MaLiangLocalRequest();
        request.Begin(texture.GetPixels32(), texture.width, texture.height, TargetPlantType, TargetZombieType);
        LastDetectionUsedCoreML = request.UsedCoreML;
        LastDetectionUsedVision = request.UsedVision || request.UsedCoreML;
        parsedResult = request.Read();
        resultRevision = drawing.Revision;
        if (parsedResult == null || !parsedResult.appearance.valid || !parsedResult.recognized
            || parsedResult.candidates == null || parsedResult.candidates.Length == 0)
        {
            SetHint(string.IsNullOrWhiteSpace(parsedResult?.message)
                ? "请画出清楚的轮廓，再点击鉴定"
                : parsedResult.message);
            GameAPP.PlaySound(SoundType.Buzzer);
            return;
        }

        if (TargetPlantType.HasValue || TargetZombieType.HasValue)
        {
            SetHint($"相似度 {parsedResult.score:P0} · 强度 {parsedResult.strength:F2}");
            OnParsed?.Invoke(parsedResult);
            return;
        }
        ShowCandidates(parsedResult, resultRevision, request);
    }

    private void ShowCandidates(MaLiangRecognitionResult result, int revision, MaLiangLocalRequest request)
    {
        var top = result.candidates
            .Where(candidate => candidate != null && (candidate.isZombie || MaLiangCoreMLEngine.IsPlayablePlant(candidate.type)))
            .Take(3)
            .ToArray();
        if (top.Length == 0) return;
        var prefab = Resources.Load<GameObject>("ui/prefabs/MultipleChoiceMenu");
        if (!(PushPrefab(prefab) is MultipleChoiceMenu menu)) return;
        menu.RegisterWindow(top.Length);
        menu.CenterWindows();
        menu.SetCancelable(true);
        menu.SetRefreshable(false);
        foreach (var candidate in top)
        {
            Sprite portrait = candidate.isZombie
                ? Round17MenuBindings.GetZombiePortrait(candidate.type)
                : Round17MenuBindings.GetPlantPortrait(candidate.type, request.GetSkinIndex(candidate), composite: true);
            if (portrait == null)
                portrait = Resources.Load<Sprite>(candidate.isZombie ? "image/brain" : "plants/peashooter/PeaShooter");
            menu.RegisterOption(candidate.name,
                $"相似度 {candidate.similarity:P0}\n{(candidate.isZombie ? "魅惑僵尸" : "植物")}",
                () =>
                {
                    if (resultRevision != revision || Result != result) return;
                    result.SelectCandidate(candidate);
                    SetHint($"已选：{candidate.name} · 相似度 {result.score:P0}");
                    menu.PopMenu();
                    OnParsed?.Invoke(result);
                }, candidate.plantType, candidate.zombieType, previewSprite: portrait);
        }
        AnimateDuringPause(menu);
    }

    private static void AnimateDuringPause(BaseMenu menu)
    {
        foreach (var animator in menu.GetComponentsInChildren<Animator>(true))
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
    }

    private void ApplyColor(Color color)
    {
        if (Surface?.Drawing != null) Surface.Drawing.Color = color;
    }

    private void UpdatePicker(Color color)
    {
        colorPicker?.SetColor(color);
    }

    internal bool FitPaletteHitArea(Graphic graphic)
    {
        if (colorButtons == null) return false;
        foreach (var button in colorButtons)
        {
            if (button == null || button.targetGraphic != graphic || !(button.transform is RectTransform slot)) continue;
            // The fill is inset from the painted border. Include the whole slot
            // in hit testing without spilling over onto a neighboring swatch.
            var fill = graphic.rectTransform;
            Vector2 min = fill.InverseTransformPoint(slot.TransformPoint(slot.rect.min));
            Vector2 max = fill.InverseTransformPoint(slot.TransformPoint(slot.rect.max));
            graphic.raycastPadding = new Vector4(min.x - fill.rect.xMin, min.y - fill.rect.yMin,
                fill.rect.xMax - max.x, fill.rect.yMax - max.y);
            return true;
        }
        return false;
    }

    public void SelectColor(int index)
    {
        if (colorButtons == null || index < 0 || index >= colorButtons.Length || colorButtons[index] == null)
            return;
        var graphic = colorButtons[index].targetGraphic;
        if (graphic == null) return;
        ApplyColor(graphic.color);
        UpdatePicker(graphic.color);
    }

    public void SelectTool(int tool)
    {
        Surface?.SetTool(tool);
        RefreshBrushLabel();
    }

    public void SetBrush(int radius)
    {
        if (Surface?.Drawing == null) return;
        Surface.Drawing.Radius = Mathf.Clamp(radius, 1, 24);
        RefreshBrushLabel();
    }

    private void RefreshBrushLabel()
    {
        if (brushLabel == null || Surface?.Drawing == null) return;
        var resolution = MaLiangCanvasData.resolution;
        brushLabel.text = $"{ToolNames[Surface.Tool]} / 笔宽 {2 * Surface.Drawing.Radius} / {resolution} × {resolution}";
    }

    public void ToggleGrid()
    {
        if (grid == null) return;
        grid.enabled = !grid.enabled;
        RefreshGridLabel();
    }

    private void RefreshGridLabel()
    {
        if (gridLabel != null) gridLabel.text = grid != null && grid.enabled ? "关网格" : "开网格";
    }

    public void Undo()
    {
        Surface?.EndStroke();
        Surface?.Drawing?.Undo();
        UpdateHistory();
    }

    public void Redo()
    {
        Surface?.EndStroke();
        Surface?.Drawing?.Redo();
        UpdateHistory();
    }

    private void Update() => UpdateHistory();

    private void UpdateHistory()
    {
        var drawing = Surface?.Drawing;
        if (drawing == null || displayedRevision == drawing.Revision) return;
        displayedRevision = drawing.Revision;
        if (resultRevision >= 0 && resultRevision != displayedRevision)
        {
            resultRevision = -1;
            parsedResult = null;
            SetDrawingHint();
        }
        if (undoButton != null) undoButton.interactable = drawing.CanUndo;
        if (redoButton != null) redoButton.interactable = drawing.CanRedo;
    }

    private void SetHint(string message)
    {
        if (drawingHint != null) drawingHint.text = message;
    }

    public void SetDrawingOnly() => SetDrawingOnly(true);

    public void SetDrawingOnly(bool drawingOnly)
    {
        DrawingOnly = drawingOnly;
        if (parseButton != null && parseButton.GetComponentInChildren<TMP_Text>(true) is TMP_Text label)
            label.text = drawingOnly ? "应用贴图" : "鉴定";
        SetDrawingHint();
    }

    private void SetDrawingHint() =>
        SetHint(DrawingOnly ? "完成绘画后点击应用贴图" : "画出植物或僵尸，再点击鉴定");

    public void SubmitDrawing(Sprite sprite) => OnDrawingSubmitted?.Invoke(sprite);
}
