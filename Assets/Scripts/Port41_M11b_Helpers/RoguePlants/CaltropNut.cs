using System.Linq;

public class CaltropNut : WallNut
{
    public override void Crashed()
    {
        if (TravelRoguePlant.HasCrushProtection(this) || this.TryProtectByCaltropPumpkin(currentCrashAttacker)) return;
        base.Crashed();
    }

    protected override int GetDamage(int damage)
    {
        bool shielded = Lawnf.Get1x1Plants(thePlantColumn, thePlantRow)
            .Any(plant => plant != null && plant.thePlantType == (int)MixData.PlantType.CaltropPot);
        return base.GetDamage(shielded ? damage / 2 : damage);
    }
}
