using System.Collections.Generic;
using NewPVZ;
using UnityEngine;

public class CursorManager
{
    private readonly Dictionary<CursorType, Texture2D> cursorSprites;
    public CursorType lastCursorType;
    public Dictionary<CursorType, Vector2> offsets;

    public CursorManager()
    {
        cursorSprites = Lawnf.GetDict<CursorType, Texture2D>("second/cursor/");
        offsets = new Dictionary<CursorType, Vector2>
        {
            [CursorType.Default] = Vector2.zero,
            [CursorType.Click] = new Vector2(40f, 0f)
        };
    }

    public void SetCursor(CursorType cursorType)
    {
        if (Application.isMobilePlatform && !Input.mousePresent)
        {
            lastCursorType = cursorType;
            return;
        }
        lastCursorType = cursorType;
        if (cursorSprites.TryGetValue(cursorType, out var tex) && tex != null)
        {
            Vector2 hotspot = offsets.TryGetValue(cursorType, out var offset) ? offset : Vector2.zero;
            Cursor.SetCursor(tex, hotspot, CursorMode.Auto);
        }
        else
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }
    }
}
