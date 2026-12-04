public class UltimateMelonCannon : MelonCannon
{
    protected override int CannonBulletType => 187;

    public override void StartShoot()
    {
        if (TryStartBurst() && Lawnf.TravelUltimate(15))
            this.SetAttributeCountdown(ReloadInterval / 3f);
    }
}
