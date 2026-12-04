using UnityEngine;

public class SunGatlingPuff : Shooter
{
    private const int SunSpike = 95;

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive())
            return null;

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, null, new Vector3(0.4f, 0.25f, 0f));
        int damage = attackDamage > 0 ? attackDamage : this.CalculateAttackDamage(20);
        GameObject shot = CreateBullet.Instance?.SetBullet(origin.x, origin.y, thePlantRow, SunSpike, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet))
            return null;

        bullet.Damage = damage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(68, 0.5f, 1f);
        return bullet;
    }
}
