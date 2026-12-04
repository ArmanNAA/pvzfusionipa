public class IFVStar : StarFruit
{
    protected override int GetBulletType() => 199;

    protected override void Start()
    {
        base.Start();
        if (!Lawnf.TravelAdvanced(34)) return;
        var connected = MagnetSystem.GetPlants(this);
        float bonus = connected.Count * .005f;
        foreach (var plant in connected)
            if (plant != null) plant.ModifyDamage(PlantDamageAdder.磁力护盾, bonus);
    }

    // The IFV star's damage handler returns without reducing health.
    public override void TakeDamage(int damage) { }
}
