public class LandSubmarineZombie : SubmarineZombie
{
    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (!isMindControlled) beforeDying = true;
    }
}
