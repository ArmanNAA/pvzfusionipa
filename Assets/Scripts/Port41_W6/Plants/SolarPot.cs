using UnityEngine;

public class SolarPot : MoneyPot
{
    protected override float ProductionInterval() =>
        Mathf.Max(3f, base.ProductionInterval() * Mathf.Clamp01(board.theSun / 15000f));

    public override void Produce()
    {
        CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.GoldCoin, 0);
        CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.NormalSun, 0);
        CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.NormalSun, 0);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        if (reason == DieReason.ByShovel)
            Lawnf.SetDroppedCard(shadow.transform.position, 950);
    }
}
