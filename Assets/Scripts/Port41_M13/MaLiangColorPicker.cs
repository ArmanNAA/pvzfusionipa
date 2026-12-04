using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MaLiangColorPicker : MonoBehaviour
{
    public MaLiangMenu menu;
    public RawImage saturationValue;
    public RawImage hueStrip;
    public RectTransform colorMarker;
    public RectTransform hueMarker;
    public TextMeshProUGUI hexLabel;
    public Image currentColor;

    private const int Resolution = 64;
    private readonly Color32[] colorPixels = new Color32[Resolution * Resolution];
    private Texture2D colorTexture;
    private Texture2D hueTexture;
    private float h;
    private float s;
    private float v;
    private float renderedHue = -1f;

    public event Action<Color> OnChanged;
    public bool Interactable => isActiveAndEnabled && UIModalInput.CanReceive(this) &&
        (menu == null || menu.Interactable);
    public Color SelectedColor { get; private set; }

    private void Awake()
    {
        if (saturationValue != null)
        {
            colorTexture = MakeTexture(Resolution, Resolution);
            saturationValue.texture = colorTexture;
            saturationValue.raycastTarget = true;
        }

        if (hueStrip != null)
        {
            hueTexture = MakeTexture(1, Resolution);
            var hues = new Color32[Resolution];
            for (int y = 0; y < Resolution; y++)
                hues[y] = Color.HSVToRGB(y / (Resolution - 1f), 1f, 1f);
            hueTexture.SetPixels32(hues);
            hueTexture.Apply(false, true);
            hueStrip.texture = hueTexture;
            hueStrip.raycastTarget = true;
        }
        Refresh();
    }

    private static Texture2D MakeTexture(int width, int height) =>
        new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = "MaLiang color picker",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

    private void OnDestroy()
    {
        if (colorTexture != null) Destroy(colorTexture);
        if (hueTexture != null) Destroy(hueTexture);
    }

    public void Pick(Vector2 point, bool hue)
    {
        if (!Interactable) return;
        if (hue)
        {
            h = Mathf.Clamp01(point.y);
            // Picking a hue on a grey swatch should produce visible color.
            if (s < 0.01f) s = 1f;
            if (v < 0.01f) v = 1f;
        }
        else
        {
            s = Mathf.Clamp01(point.x);
            v = Mathf.Clamp01(point.y);
        }
        Refresh();
        OnChanged?.Invoke(SelectedColor);
    }

    private void Refresh()
    {
        SelectedColor = Color.HSVToRGB(h, s, v);
        if (colorTexture != null && !Mathf.Approximately(renderedHue, h))
        {
            renderedHue = h;
            for (int y = 0; y < Resolution; y++)
            for (int x = 0; x < Resolution; x++)
                colorPixels[y * Resolution + x] =
                    Color.HSVToRGB(h, x / (Resolution - 1f), y / (Resolution - 1f));
            colorTexture.SetPixels32(colorPixels);
            colorTexture.Apply(false);
        }
        PositionMarker(colorMarker, new Vector2(s, v));
        PositionMarker(hueMarker, new Vector2(0.5f, h));
        if (currentColor != null) currentColor.color = SelectedColor;
        if (hexLabel != null) hexLabel.text = "#" + ColorUtility.ToHtmlStringRGB(SelectedColor);
    }

    private static void PositionMarker(RectTransform marker, Vector2 anchor)
    {
        if (marker == null) return;
        Vector2 size = marker.rect.size;
        marker.anchorMin = marker.anchorMax = anchor;
        marker.sizeDelta = size;
        marker.anchoredPosition = Vector2.zero;
    }

    public void SetColor(Color color)
    {
        Color.RGBToHSV(color, out float hue, out s, out v);
        if (s > 0.01f) h = hue;
        Refresh();
    }
}
