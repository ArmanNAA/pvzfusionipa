public class HypnoJalapeno : Jalapeno
{
    public override void AnimExplode()
    {
        if (detonated || board == null) return;
        detonated = true;

        int damage = attackDamage;
        var source = (MixData.PlantType)thePlantType;
        board.boardAction.CreateFireLine(thePlantRow, damage: 0, fromType: thePlantType,
            action: zombie => ApplyHypnoFire(zombie, damage, source));
        Die();
    }

    public override void Crashed()
    {
        if (isCrashed || uncrashable || TravelRoguePlant.HasCrushProtection(this)) return;
        isCrashed = true;
        AnimExplode();
    }

    private static void ApplyHypnoFire(Zombie zombie, int damage, MixData.PlantType source)
    {
        if (zombie == null || zombie.theStatus == (int)ZombieStatus.Dying || zombie.theHealth <= 0f) return;
        if ((long)zombie.theHealth + zombie.theFirstArmorHealth < damage / 2)
        {
            zombie.SetMindControl(0);
            if (zombie.isMindControlled) return;
        }
        zombie.TakeSourcedDamage(DamageType.Carred, damage, source);
    }
}
