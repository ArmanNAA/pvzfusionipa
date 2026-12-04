public class ShulkLotus : IceLotus
{
    protected override void Heal(Plant target)
    {
        target.GetShield(50f);
        base.Heal(target);
    }
}
