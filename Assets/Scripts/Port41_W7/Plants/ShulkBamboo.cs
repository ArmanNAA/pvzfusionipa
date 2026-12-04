using UnityEngine;

public class ShulkBamboo : Bamboo
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 1.5f;
    }

    public override void AttributeEvent()
    {
        attributeCountdown = 1.5f;
        GetShield(AdvantureData.GetResult(66, 2) ? 180 : 60);
        shieldHealth = Mathf.Min(shieldHealth, thePlantMaxHealth);
    }
}
