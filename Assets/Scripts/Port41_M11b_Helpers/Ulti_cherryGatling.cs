using UnityEngine;

public class Ulti_cherryGatling : Shooter
{
    protected virtual int GetBulletType() => 3;

    protected override GameObject FireShot()
    {
        if (board == null) return null;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 160);
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, null, new Vector3(0.45f, 0.35f, 0f));
        var go = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, GetBulletType(), 0, dmg);
        GameAPP.PlaySound(Random.Range(3, 5));
        return go;
    }
}
