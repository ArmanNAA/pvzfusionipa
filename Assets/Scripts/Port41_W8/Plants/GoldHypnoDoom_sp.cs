public class GoldHypnoDoom_sp : GoldHypnoDoom
{
    protected override bool IsSpCurse => true;

    protected override void Effect(Zombie target)
    {
        if (target.isGold)
            TurnZombie(target, (ZombieType)42);
        else if (target.CurrentAllHealth < target.TotalAllHealth * 3 / 4)
            TurnZombie(target, (ZombieType)41);
        target.SetGold();
    }
}
