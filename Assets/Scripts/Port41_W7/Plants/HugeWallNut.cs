using UnityEngine;

public class HugeWallNut : WallNut
{
    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(1f);
    }

    public override void AttributeEvent()
    {
        int nuts = 0;
        foreach (Plant plant in Lawnf.GetAllPlants(board))
            if (plant.isNut) nuts++;
        this.SetAttributeCount(nuts);
        this.SetAttributeCountdown(1f);
    }

    public override void TakeDamage(int damage)
    {
        int nuts = this.GetAttributeCount();
        float factor = 1f - nuts / (nuts + 10f);
        base.TakeDamage(Mathf.Min(thePlantMaxHealth / 3, (int)(damage * factor)));
    }
}
