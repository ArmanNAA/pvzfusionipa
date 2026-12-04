using GameLevel.Scene;
using UnityEngine;

public class FloorMgr : MonoBehaviour
{
    public int theFloorRow;

    public void Configure(BoardSceneLayout layout)
    {
        if (layout == null || theFloorRow < 0 || theFloorRow >= layout.Rows)
            return;
        var point = transform.position;
        point.y = layout.HeightAtX(theFloorRow, point.x) - 0.2f;
        transform.position = point;
    }

    private void Start()
    {
        Vector3 p = transform.position;
        float landY = Mouse.Instance != null ? Mouse.Instance.GetBoxYFromRow(theFloorRow) : Lawnf.GetBoxYFromRow(theFloorRow);
        p.y = landY - 0.2f;
        transform.position = p;
        Configure(Board.Instance?.SceneLayout);
    }
}
