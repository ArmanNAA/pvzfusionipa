using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

public class Portal : MonoBehaviour
{
    private SortingGroup sg;
    private TextMeshPro label;

    public int thePortalRow;
    public Portal next;
    public Portal pre;
    public Corner.Towards Towards;

    public static Portal CreatePortal(int theColumn, int theRow)
    {
        float x = Mouse.Instance != null ? Mouse.Instance.GetBoxXFromColumn(theColumn) : Lawnf.GetBoxXFromColumn(theColumn);
        float y = (Mouse.Instance != null ? Mouse.Instance.GetLandY(x, theRow) : Lawnf.GetBoxYFromRow(theRow)) + 0.4f;
        var prefab = Resources.Load<GameObject>("items/protal/Protal");
        var parent = Board.Instance != null ? Board.Instance.transform : null;
        GameObject go = prefab != null ? Instantiate(prefab, new Vector3(x, y, 0f), Quaternion.identity, parent) : new GameObject("Portal");
        if (prefab == null && parent != null)
        {
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0f);
        }
        if (!go.TryGetComponent<Portal>(out var portal))
            portal = go.AddComponent<Portal>();
        portal.thePortalRow = theRow;
        var sg = go.GetComponent<SortingGroup>();
        if (sg != null) sg.sortingLayerName = $"particle{Mathf.Clamp(theRow, 0, 5)}";
        return portal;
    }
    public void Die() => Destroy(gameObject);

    private void Awake()
    {
        sg = GetComponent<SortingGroup>();
        label = GetComponentInChildren<TextMeshPro>(true);
        if (transform.Find("Center") != null)
            thePortalRow = Mathf.Clamp(thePortalRow, 0, 5);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision == null || next == null) return;
        if (collision.TryGetComponent<Zombie>(out var z) && z.theStatus != 1)
        {
            Vector3 dest = next.transform.position;
            z.theZombieRow = next.thePortalRow;
            z.transform.position = dest;
            z.AdjustPosition(z.gameObject, dest);
            if (sg != null) sg.sortingLayerName = $"particle{Mathf.Clamp(thePortalRow, 0, 5)}";
        }
    }

    private void Start()
    {
        if (sg == null) sg = GetComponent<SortingGroup>();
        if (sg != null) sg.sortingLayerName = $"particle{Mathf.Clamp(thePortalRow, 0, 5)}";
        if (label != null) label.text = $"R{thePortalRow + 1}";
    }
}
