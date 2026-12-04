using UnityEngine;

public class ObsidianWallNut : WallNut
{
    private const int DamageLimit = 1000;
    private const float RegenerationInterval = 15f;


    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = RegenerationInterval;
    }

    public override void AttributeEvent()
    {
        attributeCountdown = RegenerationInterval;
        Recover(1500);
    }

    public override void TakeDamage(int damage)
    {
        if (damage <= 0)
        {
            base.TakeDamage(damage);
            return;
        }

        if (Lawnf.TravelAdvanced(AdvBuff.百炼成钢))
            damage = Mathf.Max(1, (int)(damage * 0.05f));
        base.TakeDamage(GetDamage(Mathf.Min(damage, DamageLimit)));
    }

    protected override int GetDamage(int damage)
    {
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (plant != null && plant.thePlantType == (int)MixData.PlantType.CaltropPot)
                return damage / 2;
        }
        return damage;
    }

    internal void RetaliateAgainstBite(Zombie zombie)
    {
        float damage = Lawnf.TravelAdvanced(AdvBuff.尸愁之路) ? 500f : 100f;
        if (board != null && board.boardTag.rogueShooting)
            damage *= this.GetAttributeSpeed() * 10f;

        zombie.TakeSourcedDamage(DamageType.Shieldless, (int)damage, (MixData.PlantType)thePlantType);
    }
}
