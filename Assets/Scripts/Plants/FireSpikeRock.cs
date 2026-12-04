public class FireSpikeRock : FusionSpikeRock
{
    protected override void OnAttack(Zombie zombie)
    {
        if (zombie == null) return;
        base.OnAttack(zombie);
        zombie.SetJalaed();
    }
}
