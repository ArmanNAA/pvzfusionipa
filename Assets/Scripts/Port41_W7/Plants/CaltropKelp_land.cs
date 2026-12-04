using UnityEngine;

public class CaltropKelp_land : Caltrop
{

    protected override void OnFixedUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        var cell = board.gridSystem?.GetGrid(thePlantColumn, thePlantRow);
        if (cell != null)
            ModifySpeed(PlantSpeedAdder.Self, cell.boxType == BoxType.Water || cell.WaterLevel > 0 ? 0.5f : 0f);
    }

    protected override void HitContactTarget(Zombie zombie)
    {
        zombie.TakeSourcedDamage(DamageType.Shieldless, attackDamage, (MixData.PlantType)thePlantType);
        if (!TypeMgr.IsBossZombie(zombie.theZombieType)) zombie.SetKelped(2f, land: true);
    }
}
