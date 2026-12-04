using UnityEngine;

public class Ulti_bigGatling : Shooter
{
    protected virtual Bullet Shoot1()
    {
        var go = AnimShoot();
        return go != null ? go.GetComponent<Bullet>() : null;
    }

    protected override GameObject FireShot()
    {
        if (board == null) return null;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 200);
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, null, new Vector3(0.45f, 0.35f, 0f));
        var go = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, 11, 0, dmg);
        GameAPP.PlaySound(Random.Range(3, 5));
        return go;
    }
}
