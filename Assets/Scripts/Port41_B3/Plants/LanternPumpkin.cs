using UnityEngine;

public class LanternPumpkin : Pumpkin
{
    private const float HealInterval = 15f;

    protected override void Start()
    {
        base.Start();
        this.SetAttributeCountdown(HealInterval);
    }

    public override void AttributeEvent()
    {
        this.SetAttributeCountdown(HealInterval);
        int light = this.GetLightLevel();
        if (light > 1) Recover(150 * (light - 1));
    }

    public override void OnCreate(int theColumn, int theRow)
    {
        base.OnCreate(theColumn, theRow);
        CreatePlant.Instance?.AdjustLightLevel(theColumn, theRow, 1, 1);
    }

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        base.OnMove(originalColumn, originalRow, newColumn, newRow);
        CreatePlant.Instance?.AdjustLightLevel(originalColumn, originalRow, -1, 1);
        CreatePlant.Instance?.AdjustLightLevel(newColumn, newRow, 1, 1);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        base.DieEventMustExecute(reason);
        CreatePlant.Instance?.AdjustLightLevel(thePlantColumn, thePlantRow, -1, 1);
    }
}
