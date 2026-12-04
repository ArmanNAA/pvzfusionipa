using UnityEngine;

public class FireCattail : CattailPlant
{
    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1() => ShootTrackingProjectile("Shoot", (int)CreateBullet.BulletType.FireTrack);
}
