using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

public class MaLiangCanvasData : IDisposable
{
    public const int resolution = 256;
    private const int HistoryLimit = 12;

    public Color32 Color = new Color32(32, 28, 22, 255);
    public int Radius = 3;
    public bool Eraser;
    private Color32[] pixels = new Color32[resolution * resolution];
    private readonly List<Color32[]> undo = new List<Color32[]>();
    private readonly List<Color32[]> redo = new List<Color32[]>();
    private int[] fillQueue;
    private Color32[] shapeBase;
    private bool painting;
    private Vector2 previous;

    public bool CanUndo => undo.Count > 0;
    public bool CanRedo => redo.Count > 0;
    public int Revision { get; private set; }
    public Texture2D Texture { get; private set; }

    public MaLiangCanvasData()
    {
        Texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
        {
            name = "Runtime drawing",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point
        };
        Upload();
    }

    public void Begin(Vector2 point)
    {
        End();
        Remember();
        painting = true;
        previous = point;
        Stamp(point);
        Upload();
    }

    public void Paint(Vector2 point)
    {
        if (!painting || point == previous) return;
        DrawLine(previous, point);
        previous = point;
        Upload();
    }

    public void End()
    {
        painting = false;
        shapeBase = null;
    }

    public void Clear()
    {
        End();
        Remember();
        Array.Clear(pixels, 0, pixels.Length);
        Upload();
    }

    public void BeginShape()
    {
        End();
        Remember();
        shapeBase = undo[undo.Count - 1];
    }

    public void PreviewShape(Vector2 start, Vector2 end, int tool)
    {
        if (shapeBase == null) return;
        Array.Copy(shapeBase, pixels, pixels.Length);
        if (tool == MaLiangDrawSurface.ellipse)
        {
            Vector2 center = (start + end) * 0.5f;
            Vector2 radii = (end - start) * 0.5f;
            Vector2 last = center + new Vector2(radii.x, 0);
            for (int i = 1; i <= 128; i++)
            {
                float angle = i * (2f * Mathf.PI / 128f);
                Vector2 next = center + new Vector2(Mathf.Cos(angle) * radii.x, Mathf.Sin(angle) * radii.y);
                DrawLine(last, next);
                last = next;
            }
        }
        else if (tool == MaLiangDrawSurface.rectangle)
        {
            var x = new Vector2(end.x, start.y);
            var y = new Vector2(start.x, end.y);
            DrawLine(start, x);
            DrawLine(x, end);
            DrawLine(end, y);
            DrawLine(y, start);
        }
        else DrawLine(start, end);
        Upload();
    }

    private void DrawLine(Vector2 start, Vector2 end)
    {
        int radius = Mathf.Clamp(Radius, 1, 24);
        int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, end) / Mathf.Min(1f, radius * 0.5f)));
        for (int i = 0; i <= steps; i++)
            Stamp(Vector2.LerpUnclamped(start, end, (float)i / steps));
    }

    private void Stamp(Vector2 point)
    {
        int center = PixelIndex(point);
        int px = center % resolution, py = center / resolution;
        int radius = Mathf.Clamp(Radius, 1, 24);
        Color32 ink = Eraser ? default : Color;
        for (int y = Mathf.Max(0, py - radius); y <= Mathf.Min(resolution - 1, py + radius); y++)
        for (int x = Mathf.Max(0, px - radius); x <= Mathf.Min(resolution - 1, px + radius); x++)
        {
            int dx = x - px, dy = y - py;
            if (dx * dx + dy * dy <= radius * radius)
                pixels[y * resolution + x] = ink;
        }
    }

    public void Fill(Vector2 point)
    {
        End();
        int initial = PixelIndex(point);
        Color32 original = pixels[initial];
        if (original.Equals(Color)) return;
        Remember();
        if (fillQueue == null) fillQueue = new int[pixels.Length];
        int end = 0;
        QueuePixel(initial, original, ref end);
        for (int head = 0; head < end; head++)
        {
            int index = fillQueue[head];
            if (index % resolution > 0) QueuePixel(index - 1, original, ref end);
            if (index % resolution < resolution - 1) QueuePixel(index + 1, original, ref end);
            if (index >= resolution) QueuePixel(index - resolution, original, ref end);
            if (index < pixels.Length - resolution) QueuePixel(index + resolution, original, ref end);
        }
        Upload();
    }

    private void QueuePixel(int index, Color32 color, ref int end)
    {
        if (!pixels[index].Equals(color)) return;
        pixels[index] = Color;
        fillQueue[end++] = index;
    }

    public Color32 Sample(Vector2 point) => pixels[PixelIndex(point)];

    private static int PixelIndex(Vector2 point)
    {
        int x = Mathf.Clamp(Mathf.RoundToInt(point.x), 0, resolution - 1);
        int y = Mathf.Clamp(Mathf.RoundToInt(point.y), 0, resolution - 1);
        return y * resolution + x;
    }

    private void Remember()
    {
        redo.Clear();
        AddSnapshot(undo);
    }

    private void AddSnapshot(List<Color32[]> history)
    {
        if (history.Count >= HistoryLimit) history.RemoveAt(0);
        history.Add((Color32[])pixels.Clone());
    }

    public void Undo() => Restore(undo, redo);
    public void Redo() => Restore(redo, undo);

    private void Restore(List<Color32[]> from, List<Color32[]> to)
    {
        End();
        if (from.Count == 0) return;
        AddSnapshot(to);
        pixels = from[from.Count - 1];
        from.RemoveAt(from.Count - 1);
        Upload();
    }

    public byte[] EncodePNG() => Texture != null ? Texture.EncodeToPNG() : Array.Empty<byte>();

    private void Upload()
    {
        Texture.SetPixels32(pixels);
        Texture.Apply(false);
        Revision++;
    }

    public virtual void Dispose()
    {
        End();
        undo.Clear();
        redo.Clear();
        if (Texture == null) return;
        if (Application.isPlaying) Object.Destroy(Texture);
        else Object.DestroyImmediate(Texture);
        Texture = null;
    }
}
