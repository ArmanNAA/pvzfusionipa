using UnityEngine;

public class FogBlock : MonoBehaviour
{
    public int fogColumn;
    public int fogRow;
    public bool isOver;
    public bool fading;
    public Color color1 = new Color(0.86f, 0.87f, 1f, 1f);
    public Color color2 = new Color(0.63f, 0.64f, 0.76f, 1f);

    private SpriteRenderer spriteRenderer;
    private float opacity;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            spriteRenderer.color = color1;
    }

    private void Update()
    {
        if (spriteRenderer == null) return;

        bool clear = fading || EvolutionFogSystem.IsCellIlluminated(fogColumn, fogRow);
        opacity = Mathf.MoveTowards(opacity, clear ? 0f : 1f, Time.deltaTime * (clear ? 2f : 1.5f));
        var color = Color.Lerp(color1, color2, Mathf.PingPong(Time.time * 0.35f, 1f));
        color.a *= opacity;
        spriteRenderer.color = color;
        isOver = opacity >= 1f;
    }

    private void Start()
    {
        SetLayer();
        opacity = fading ? 0f : 1f;
        isOver = !fading;
        if (spriteRenderer != null)
        {
            Color c = color1;
            c.a *= opacity;
            spriteRenderer.color = c;
        }
    }

    private void SetLayer()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = Mathf.Max(spriteRenderer.sortingOrder, fogRow * 10 + fogColumn + 100);
            spriteRenderer.enabled = true;
        }
    }
}
