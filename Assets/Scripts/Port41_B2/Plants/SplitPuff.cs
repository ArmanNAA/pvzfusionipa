using UnityEngine;

public class SplitPuff : SplitPea
{
    private const int ProjectileType = (int)CreateBullet.BulletType.PuffPea;

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    public override GameObject AnimShoot2() => Shoot2()?.gameObject;

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;
        return ConfigureShot(ShootBackward(ProjectileType, attackDamage));
    }

    protected override Bullet Shoot2()
    {
        if (board == null || GameAPP.theGameStatus != 0 || CreateBullet.Instance == null) return null;
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, thePlantRow, ProjectileType, 3);
        GameAPP.PlaySound(Random.Range(3, 5));
        return ConfigureShot(shot);
    }

    private Bullet ConfigureShot(GameObject shot)
    {
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        return bullet;
    }
}
