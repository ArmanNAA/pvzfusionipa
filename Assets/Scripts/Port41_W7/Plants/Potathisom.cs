using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

public class Potathisom : PotatoMine
{
    public GameObject seedPrefab;

    protected override void Start()
    {
        base.Start();
        anim.Play("unrised");
    }

    public override void AttributeEvent()
    {
        BeginRise(.5f);
        anim.SetTrigger("rise");
    }

    protected override void BombEffect()
    {
        if (board == null) return;
        board.boardAction.SetDoom(thePlantColumn, thePlantRow, true, damage: attackDamage, fromType: thePlantType);

        if (seedPrefab == null) return;
        var cells = new List<Vector2Int>();
        for (int row = 0; row < board.roadNum; row++)
        for (int column = 0; column < board.columnNum; column++)
        {
            if (column == thePlantColumn && row == thePlantRow) continue;
            if (Lawnf.Get1x1Plants(column, row).Any(p => p != null && !p.isFly && !p.isPot && !p.isPumpkin)) continue;
            cells.Add(new Vector2Int(column, row));
        }
        Vector3 origin = shadow.transform.position + Vector3.up * .5f;
        for (int i = 0; i < 5 && cells.Count > 0; i++)
        {
            int index = Random.Range(0, cells.Count);
            Vector2Int cell = cells[index];
            cells.RemoveAt(index);
            var spawned = Instantiate(seedPrefab, origin, Quaternion.identity, board.transform);
            if (!spawned.TryGetComponent(out PotatoSeed seed)) continue;
            seed.board = board;
            seed.theColumn = cell.x;
            seed.theRow = cell.y;
            if (spawned.TryGetComponent(out SortingGroup group))
                group.sortingLayerName = $"bullet{board.VisualRow(Mathf.Max(cell.y, thePlantRow))}";
        }
    }
}
