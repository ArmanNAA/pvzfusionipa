using System.Collections.Generic;
using UnityEngine;

public class MagnetLineMgr : MonoBehaviour
{
    public static MagnetLineMgr Instance;
    public List<MagnetLine> magnetLines = new List<MagnetLine>();

    private void Awake() { Instance = this; }

    private bool SameLine(MagnetLine l, int c0, int r0, int c1, int r1)
    {
        return l != null && ((l.firstColumn == c0 && l.firstRow == r0 && l.secondColumn == c1 && l.secondRow == r1)
            || (l.firstColumn == c1 && l.firstRow == r1 && l.secondColumn == c0 && l.secondRow == r0));
    }

    public MagnetLine GetLine(int c0, int r0, int c1, int r1)
    {
        foreach (var l in magnetLines)
            if (SameLine(l, c0, r0, c1, r1)) return l;
        var prefab = Resources.Load<GameObject>("magnet/MagnetLine");
        if (prefab == null) return null;
        var go = Instantiate(prefab, Board.Instance != null ? Board.Instance.transform : null);
        if (!go.TryGetComponent<MagnetLine>(out var line))
            line = go.AddComponent<MagnetLine>();
        line.SetLinePositions(c0, r0, c1, r1);
        magnetLines.Add(line);
        return line;
    }

    public MagnetLine DestoryLine(int c0, int r0, int c1, int r1)
    {
        for (int i = magnetLines.Count - 1; i >= 0; i--)
        {
            if (SameLine(magnetLines[i], c0, r0, c1, r1))
            {
                var line = magnetLines[i];
                magnetLines.RemoveAt(i);
                if (line != null) Destroy(line.gameObject);
                return line;
            }
        }
        return null;
    }
}
