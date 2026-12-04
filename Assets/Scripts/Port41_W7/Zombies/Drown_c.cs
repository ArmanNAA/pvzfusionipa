public class Drown_c : Drown_b
{
    public override void AnimThrow()
    {
        if (!CanThrow) return;
        bool found = false;
        foreach (var target in GetThrowTargets())
        {
            AimTrident(GetDrownWeapon(), target, 300);
            found = true;
        }
        if (!found) GetDrownWeapon();
    }
}
