public class SniperPot : PeaPot
{
    protected override void OnPlantShoot(object source)
    {
        if (source is not SniperPea sniper || !ContainsShooter(sniper)) return;
        this.AddAttributeCount(1);
        if (this.GetAttributeCount() != 6) return;
        this.SetAttributeCount(0);
        sniper.PublicShoot1();
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        base.DieEventMustExecute(reason);
        if ((int)reason == 7) Lawnf.SetDroppedCard(shadow.transform.position, (MixData.PlantType)1473);
    }
}
