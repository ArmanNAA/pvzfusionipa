using UnityEngine;

public class DoomGatling : Shooter
{
    private int doomTimes;

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null) shoot = Port41BulletHelper.FindChildRecursive(transform, "Shoot");
    }

    protected override GameObject FireShot()
    {
        var bullet = Shoot1();
        return bullet != null ? bullet.gameObject : null;
    }

    protected override Bullet Shoot1()
    {
        int shotLimit = Lawnf.TravelAdvanced(AdvBuff.核能威慑) ? 4 : 16;
        bool big = ++doomTimes >= shotLimit;
        Transform nozzle = shoot != null && shoot.childCount > 0 ? shoot.GetChild(0) : shoot;
        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, nozzle, new Vector3(0.5f, 0.4f, 0f));
        var shot = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow, big ? 126 : 23, 0,
            big ? attackDamage * 6 : attackDamage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.fromType = (MixData.PlantType)thePlantType;
        if (big)
        {
            doomTimes = 0;
            if (!Lawnf.TravelAdvanced(AdvBuff.枕戈待旦))
                thePlantAttackCountDown = thePlantAttackInterval * 3f;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return bullet;
    }
}
