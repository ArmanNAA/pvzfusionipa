public class MelonUmbrella : CornUmbrella
{
    public int storgedDamage;

    public override void Block(Bullet incoming)
    {
        if (incoming != null) storgedDamage = incoming.Damage;
        ReturnMelon(incoming);
    }

    protected override void BlockEffect(Zombie target)
    {
        target.TakeSourcedDamage(DamageType.MaxDamage, storgedDamage + attackDamage, (MixData.PlantType)thePlantType);
        target.KnockBack(UmbrellaPot != null ? 3f : 2f);
    }
}
