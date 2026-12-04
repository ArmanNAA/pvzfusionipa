using UnityEngine;

public class IceCaltrop : Caltrop
{

    protected override void HitContactTarget(Zombie target)
    {
        target.TakeSourcedDamage(DamageType.IceShieldless, attackDamage, (MixData.PlantType)thePlantType);
        target.AddfreezeLevel(10);
    }
}
