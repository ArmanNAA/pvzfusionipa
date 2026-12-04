public class TumbleShield : TumbleSnow
{
    private bool breaked;

    protected override void Awake()
    {
        base.Awake();
        isNut = true;
    }

    protected override void AttackZombie(Zombie zombie)
    {
        base.AttackZombie(zombie);
        if (breaked || zombie == null || !(zombie is IRedSignal signal)) return;

        breaked = true;
        signal.BreakDown(zombie.Column, zombie.theZombieRow);
    }

    public override void Crashed()
    {
        if (!TravelRoguePlant.HasCrushProtection(this))
            TakeDamage(500);
    }
}
