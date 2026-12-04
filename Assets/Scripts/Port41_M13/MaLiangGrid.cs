using UnityEngine;
using UnityEngine.UI;

public class MaLiangGrid : MaskableGraphic
{
    [Range(8, 128)]
    public int cells;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();
        Rect bounds = rectTransform.rect;
        if (bounds.width <= 0f || bounds.height <= 0f) return;
        int count = Mathf.Clamp(cells, 8, 128);
        float halfLine = canvas != null ? 0.5f / Mathf.Max(1f, canvas.scaleFactor) : 0.5f;
        for (int i = 1; i < count; i++)
        {
            float fraction = i / (float)count;
            float x = Mathf.Lerp(bounds.xMin, bounds.xMax, fraction);
            float y = Mathf.Lerp(bounds.yMin, bounds.yMax, fraction);
            AddRect(helper, x - halfLine, bounds.yMin, x + halfLine, bounds.yMax);
            AddRect(helper, bounds.xMin, y - halfLine, bounds.xMax, y + halfLine);
        }
    }

    private void AddRect(VertexHelper helper, float left, float bottom, float right, float top)
    {
        int first = helper.currentVertCount;
        helper.AddVert(new Vector2(left, bottom), color, Vector2.zero);
        helper.AddVert(new Vector2(left, top), color, Vector2.up);
        helper.AddVert(new Vector2(right, top), color, Vector2.one);
        helper.AddVert(new Vector2(right, bottom), color, Vector2.right);
        helper.AddTriangle(first, first + 1, first + 2);
        helper.AddTriangle(first + 2, first + 3, first);
    }
}
