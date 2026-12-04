using UnityEngine;

public class SunSquash : Squash
{
    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCount(1);
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (board == null) return;
        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        int nextCount = this.GetAttributeCount() + 1;
        int cost = 25 * nextCount;
        if (reason != DieReason.ByShovel && board.theSun >= cost && board.createPlant != null)
        {
            int column = board.SceneLayout?.NearestColumn(position.x) ?? Lawnf.GetColumnFromX(position.x);
            var spawned = board.createPlant.SetPlant(column, thePlantRow, thePlantType);
            if (spawned != null && spawned.TryGetComponent<Plant>(out var successor))
            {
                successor.SetAttributeCount(nextCount);
                board.UseSun(cost);
                return;
            }
        }

        var factory = CreateItem.Instance;
        factory?.SetCoin(0, 0, (int)ItemType.NormalSun, 0, position);
        factory?.SetCoin(0, 0, (int)ItemType.NormalSun, 0, position);
    }
}
