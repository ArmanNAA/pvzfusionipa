using System.Collections.Generic;
using UnityEngine;

public class DoomSunflower : SunFlower
{

    protected override void ProduceSun()
    {
        GameAPP.PlaySound(Random.Range(3, 5), 0.3f);
        CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.NormalSun, 0);
        if (board == null || board.createPlant == null) return;

        var neighbors = new List<Vector2Int>(9);
        for (int column = Mathf.Max(0, thePlantColumn - 1);
             column <= Mathf.Min(board.columnNum - 1, thePlantColumn + 1); column++)
        {
            for (int row = Mathf.Max(0, thePlantRow - 1);
                 row <= Mathf.Min(board.roadNum - 1, thePlantRow + 1); row++)
                neighbors.Add(new Vector2Int(column, row));
        }

        while (neighbors.Count > 0)
        {
            int index = Random.Range(0, neighbors.Count);
            Vector2Int cell = neighbors[index];
            if (board.createPlant.SetPlant(cell.x, cell.y, (int)MixData.PlantType.DoomSeed) != null)
                break;
            neighbors.RemoveAt(index);
        }
    }
}
