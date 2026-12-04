using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Sprites;
using UnityEngine.UI;
using PlantType = MixData.PlantType;

public class ScratchCell : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler,
    IInitializePotentialDragHandler, IEndDragHandler, ICancelHandler
{
    [Header("RenderTexture 设置")]
    public RenderTexture scratchRT;
    public int width;
    public int height;
    [Header("笔刷设置")]
    public Texture2D brushTexture;
    [Range(0.01f, 0.3f)]
    public float brushSize;
    [Header("平滑插值")]
    public int interpolationSteps;
    [Header("调试")]
    public bool showDebugLog;
    [Header("进度")]
    [Range(0, 1)]
    public float scratchProgress;
    public Image lockIcon;
    public PlantType? thePlantType;
    public ZombieType? theZombieType;

    private const int MaximumMaskSide = 256;
    private static readonly int MaskTexture = Shader.PropertyToID("_MaskTex");
    private static readonly int RawMaskUV = Shader.PropertyToID("_MaskUsesRawUV");
    private static readonly int PresentTexture = Shader.PropertyToID("_PresentTex");
    private static readonly int PresentUVRect = Shader.PropertyToID("_PresentUVRect");

    public static int ActiveMaskCount { get; private set; }
    public static long ActiveMaskBytes { get; private set; }
    public bool Unlocked => unlocked;

    private Image image;
    private Material sourceMaterial;
    private Material tempMaterial;
    private RectTransform rectTransform;
    private Texture2D stagingTexture;
    private RenderTexture ownedMask;
    private Sprite prizeSprite;
    private byte[] maskPixels;
    private long ownedMaskBytes;
    private int channelCount;
    private int erasedPixels;
    private bool dirty;
    private bool unlocked;
    private int? pointer;
    private Vector2 previousUV;

    private void Awake()
    {
        image = GetComponent<Image>();
        rectTransform = transform as RectTransform;
        if (image != null) sourceMaterial = image.material;
    }

    private void OnEnable() => UIModalInput.WorldInputBlocked += ClearPointer;

    private void OnDisable()
    {
        UIModalInput.WorldInputBlocked -= ClearPointer;
        ResetScratch();
    }

    private void OnDestroy() => ResetScratch();

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) ClearPointer();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) ClearPointer();
    }

    public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (pointer.HasValue || eventData.button != PointerEventData.InputButton.Left || !CanScratch()
            || !TryGetUV(eventData, out var uv)) return;
        pointer = eventData.pointerId;
        previousUV = uv;
        DrawAtUV(uv);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (pointer != eventData.pointerId || !CanScratch() || !TryGetUV(eventData, out var uv)) return;
        DrawStroke(previousUV, uv);
        previousUV = uv;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (pointer != eventData.pointerId) return;
        OnDrag(eventData);
        ClearPointer();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (pointer == eventData.pointerId) ClearPointer();
    }

    public void OnCancel(BaseEventData eventData) => ClearPointer();

                    public void DrawAtUV(Vector2 uv)
    {
        if (!CanScratch()) return;
        float cx = Mathf.Clamp01(uv.x);
        float cy = Mathf.Clamp01(uv.y);
        Vector2 clamped = new Vector2(cx, cy);
        DrawStroke(clamped, clamped);
        previousUV = clamped;
    }

                    public float GetScratchProgressSync()
    {
        if (maskPixels != null && maskPixels.Length > 0 && channelCount > 0)
        {
            int total = Mathf.Max(1, maskPixels.Length / channelCount);
            scratchProgress = Mathf.Clamp01((float)erasedPixels / total);
        }
        return scratchProgress;
    }

    public void UnlockCell()
    {
        unlocked = true;
        if (lockIcon != null)
        {
            lockIcon.raycastTarget = false;
            lockIcon.enabled = false;
        }
    }

    public void SetPlantType(PlantType plantType)
    {
        thePlantType = plantType;
        theZombieType = null;
    }

                    public void SetZombieType(ZombieType zombieType)
    {
        theZombieType = zombieType;
        thePlantType = null;
        Sprite zSprite = EvolutionZombieIndex.GetPortrait((int)zombieType);
        if (zSprite != null) SetPrizeTexture(zSprite);
        if (zSprite != null && zSprite.texture != null)
            CalculateTextureUV(zSprite.texture);
    }

    public void SetPrizeTexture(Sprite prizeSprite)
    {
        this.prizeSprite = prizeSprite;
        if (tempMaterial != null) ApplyPrizeTexture();
    }

    public void ResetScratch()
    {
        ClearPointer();
        erasedPixels = 0;
        scratchProgress = 0f;
        dirty = false;
        if (tempMaterial != null)
        {
            if (image != null && image.material == tempMaterial) image.material = sourceMaterial;
            DestroyOwned(tempMaterial);
            tempMaterial = null;
        }
        if (stagingTexture != null)
        {
            DestroyOwned(stagingTexture);
            stagingTexture = null;
        }
        maskPixels = null;
        if (!ReferenceEquals(ownedMask, null))
        {
            if (scratchRT == ownedMask) scratchRT = null;
            if (ownedMask != null)
            {
                ownedMask.Release();
                DestroyOwned(ownedMask);
            }
            ownedMask = null;
            ActiveMaskCount--;
            ActiveMaskBytes -= ownedMaskBytes;
            ownedMaskBytes = 0;
        }
    }

    private bool CanScratch() => isActiveAndEnabled && Unlocked && UIModalInput.CanReceive(this);
    private void ClearPointer() => pointer = null;

    private bool TryGetUV(PointerEventData eventData, out Vector2 uv)
    {
        uv = default;
        if (rectTransform == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform, eventData.position, eventData.pressEventCamera, out Vector2 local))
            return false;
        Rect rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f) return false;
        uv = new Vector2(Mathf.InverseLerp(rect.xMin, rect.xMax, local.x), Mathf.InverseLerp(rect.yMin, rect.yMax, local.y));
        return true;
    }

    private void DrawStroke(Vector2 start, Vector2 end)
    {
        if (!PrepareMask()) return;
        float brushRadius = Mathf.Clamp(brushSize, 0.01f, 0.3f) * 0.5f;
        int steps = Mathf.CeilToInt(Vector2.Distance(start, end) / (brushRadius * 0.6f));
        if (steps > 0) steps = Mathf.Clamp(Mathf.Max(steps, interpolationSteps), 1, 512);
        if (steps <= 0) EraseCircle(end, brushRadius);
        else
        {
            for (int i = 1; i <= steps; i++)
                EraseCircle(Vector2.Lerp(start, end, i / (float)steps), brushRadius);
        }
        scratchProgress = (float)erasedPixels / (stagingTexture.width * stagingTexture.height);
    }

    private void EraseCircle(Vector2 uv, float radius)
    {
        int w = stagingTexture.width;
        int h = stagingTexture.height;
        float centerX = Mathf.Clamp01(uv.x) * (w - 1);
        float centerY = Mathf.Clamp01(uv.y) * (h - 1);
        float radiusX = Mathf.Max(1f, radius * w);
        float radiusY = Mathf.Max(1f, radius * h);
        int minX = Mathf.Max(0, Mathf.FloorToInt(centerX - radiusX));
        int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(centerX + radiusX));
        int minY = Mathf.Max(0, Mathf.FloorToInt(centerY - radiusY));
        int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(centerY + radiusY));
        for (int y = minY; y <= maxY; y++)
        {
            float dy = (y - centerY) / radiusY;
            for (int x = minX; x <= maxX; x++)
            {
                int index = (y * w + x) * channelCount;
                if (maskPixels[index] == 0) continue;
                float dx = (x - centerX) / radiusX;
                if (dx * dx + dy * dy > 1f) continue;
                maskPixels[index] = 0;
                if (channelCount != 1) maskPixels[index + 1] = maskPixels[index + 2] = 0;
                erasedPixels++;
                dirty = true;
            }
        }
    }

    private bool PrepareMask()
    {
        if (stagingTexture != null) return true;
        if (sourceMaterial == null || !sourceMaterial.HasProperty(MaskTexture)) return false;
        int w = Mathf.Clamp(width, 32, MaximumMaskSide);
        int h = Mathf.Clamp(height, 32, MaximumMaskSide);
        bool singleChannel = SystemInfo.SupportsTextureFormat(TextureFormat.R8)
            && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8);
        channelCount = singleChannel ? 1 : 4;
        maskPixels = new byte[w * h * channelCount];
        for (int i = 0; i < maskPixels.Length; i++) maskPixels[i] = byte.MaxValue;

        stagingTexture = new Texture2D(w, h, singleChannel ? TextureFormat.R8 : TextureFormat.RGBA32, false, true)
        {
            name = "Scratch mask upload",
            hideFlags = HideFlags.DontSave,
            wrapMode = TextureWrapMode.Clamp
        };
        tempMaterial = new Material(sourceMaterial) { name = "Scratch cell instance", hideFlags = HideFlags.DontSave };
        tempMaterial.SetFloat(RawMaskUV, 1f);
        ApplyPrizeTexture();

        if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
        {
            var mask = new RenderTexture(w, h, 0, singleChannel ? RenderTextureFormat.R8 : RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Linear)
            {
                name = "Scratch mask",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            if (mask.Create())
            {
                scratchRT = ownedMask = mask;
                ownedMaskBytes = (long)w * h * channelCount;
                ActiveMaskCount++;
                ActiveMaskBytes += ownedMaskBytes;
            }
            else DestroyOwned(mask);
        }
        tempMaterial.SetTexture(MaskTexture, ownedMask != null ? (Texture)ownedMask : stagingTexture);
        image.material = tempMaterial;
        dirty = true;
        if (showDebugLog) Debug.Log($"Scratch mask allocated {w}x{h}.", this);
        return true;
    }

    private void ApplyPrizeTexture()
    {
        if (prizeSprite == null)
        {
            tempMaterial.SetTexture(PresentTexture, sourceMaterial.GetTexture(PresentTexture));
            tempMaterial.SetVector(PresentUVRect, new Vector4(1f, 1f, 0f, 0f));
            return;
        }

        Vector4 bounds = DataUtility.GetOuterUV(prizeSprite);
        tempMaterial.SetTexture(PresentTexture, prizeSprite.texture);
        tempMaterial.SetVector(PresentUVRect, new Vector4(bounds.z - bounds.x, bounds.w - bounds.y, bounds.x, bounds.y));
    }

    private void LateUpdate()
    {
        if (!dirty) return;
        dirty = false;
        stagingTexture.SetPixelData(maskPixels, 0);
        stagingTexture.Apply(false, false);
        if (ownedMask == null) return;
        var active = RenderTexture.active;
        try { Graphics.Blit(stagingTexture, ownedMask); }
        finally { RenderTexture.active = active; }
    }

    private static void DestroyOwned(UnityEngine.Object value)
    {
        if (Application.isPlaying) Destroy(value);
        else DestroyImmediate(value);
    }

        private void CalculateTextureUV(Texture texture)
    {
        if (texture == null || tempMaterial == null || rectTransform == null) return;
        Rect r = rectTransform.rect;
        float tw = Mathf.Max(1f, texture.width);
        float th = Mathf.Max(1f, texture.height);
        float rw = Mathf.Max(1f, r.width);
        float rh = Mathf.Max(1f, r.height);
        tempMaterial.SetVector(PresentUVRect, new Vector4(0f, 0f, Mathf.Min(1f, rw / tw), Mathf.Min(1f, rh / th)));
    }

        private Texture2D CreateBrushTexture(int size = 128)
    {
        int dim = Mathf.Clamp(size, 16, 256);
        var tex = new Texture2D(dim, dim, TextureFormat.Alpha8, false);
        var px = new Color[dim * dim];
        float half = dim * 0.5f;
        for (int y = 0; y < dim; y++)
            for (int x = 0; x < dim; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                px[y * dim + x] = new Color(1f, 1f, 1f, d <= 1f ? 1f : 0f);
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

        private bool GetUVFromScreen(Vector2 screenPosition, out Vector2 uv)
    {
        uv = Vector2.zero;
        if (rectTransform == null) rectTransform = transform as RectTransform;
        if (rectTransform == null) return false;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPosition, Camera.main, out var local))
            return false;
        Rect rect = rectTransform.rect;
        uv = new Vector2(Mathf.InverseLerp(rect.xMin, rect.xMax, local.x), Mathf.InverseLerp(rect.yMin, rect.yMax, local.y));
        return uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f;
    }

        private void Update()
    {
        if (!dirty && erasedPixels <= 0) return;
        if (maskPixels != null && maskPixels.Length > 0 && channelCount > 0)
        {
            int total = Mathf.Max(1, maskPixels.Length / channelCount);
            scratchProgress = Mathf.Clamp01((float)erasedPixels / total);
        }
    }

            public void LockCell()
    {
        unlocked = false;
        ClearPointer();
        if (lockIcon != null)
        {
            lockIcon.enabled = true;
            lockIcon.raycastTarget = true;
        }
    }
}
