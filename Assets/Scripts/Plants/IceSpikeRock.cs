public class IceSpikeRock : FusionSpikeRock
{
    protected override void OnAttack(Zombie zombie)
    {
        if (zombie == null) return;
        base.OnAttack(zombie);
        zombie.SetCold(15f);
        zombie.AddfreezeLevel(5);
    }
}
