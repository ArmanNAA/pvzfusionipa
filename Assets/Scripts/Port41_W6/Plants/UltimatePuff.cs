using UnityEngine;

public class UltimatePuff : UltimateMelon
{

    protected override int GetBulletType() => CheckBuff() ? 216 : 159;

    protected override GameObject FireShot()
    {
        if (board == null) return null;
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.45f, 0.35f, 0f));
        Zombie target = ThrowerSearchZombie();
        var shot = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, thePlantRow,
            target != null ? target.gameObject : null, GetBulletType(), attackDamage, flightTime: flightTime);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.parentPlant = gameObject;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(57, 0.5f, 1f);
        return shot;
    }

    public virtual bool CheckBuff()
    {
        if (!Lawnf.TravelAdvanced(3008)) return false;
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (plant != null && plant.thePlantType == (int)MixData.PlantType.UltimateSnowGatlingPuff)
                return true;
        }
        return false;
    }
}
