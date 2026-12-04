public class GarlicUmbrella : CornUmbrella
{
    protected override void BlockEffect(Zombie z)
    {
        z.TakeSourcedDamage(DamageType.Shieldless, 40, (MixData.PlantType)thePlantType);
        if (z.theStatus == (int)ZombieStatus.Dying) return;

        var pot = UmbrellaPot;
        bool hasUmbrellaPot = pot != null && pot.thePlantType == (int)MixData.PlantType.UmbrellaPot;
        z.KnockBack(hasUmbrellaPot ? 4f : 2f);
        z.Garliced();
    }
}
