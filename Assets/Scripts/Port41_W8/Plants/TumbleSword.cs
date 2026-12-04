public class TumbleSword : TumbleSnow
{
    private bool breaked;

    protected override void AttackZombie(Zombie zombie)
    {
        base.AttackZombie(zombie);
        if (breaked || zombie == null || !(zombie is IGreenSign signal)) return;

        breaked = true;
        signal.BreakDown(zombie.Column, zombie.theZombieRow);
    }
}
