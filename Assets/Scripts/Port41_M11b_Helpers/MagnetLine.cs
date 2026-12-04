using UnityEngine;

public class MagnetLine : MonoBehaviour
{
    private LineRenderer lineRenderer;
    public int firstColumn;
    public int firstRow;
    public int secondColumn;
    public int secondRow;

    private void Awake() { lineRenderer = GetComponent<LineRenderer>(); }

    public void SetLinePositions(int column0, int row0, int column1, int row1)
    {
        firstColumn = column0;
        firstRow = row0;
        secondColumn = column1;
        secondRow = row1;
        if (lineRenderer == null || Mouse.Instance == null) return;
        Vector3 p0 = new Vector3(Mouse.Instance.GetBoxXFromColumn(column0), Mouse.Instance.GetBoxYFromRow(row0), 0f);
        Vector3 p1 = new Vector3(Mouse.Instance.GetBoxXFromColumn(column1), Mouse.Instance.GetBoxYFromRow(row1), 0f);
        lineRenderer.positionCount = 2;
        lineRenderer.SetPosition(0, p0);
        lineRenderer.SetPosition(1, p1);
    }
}
