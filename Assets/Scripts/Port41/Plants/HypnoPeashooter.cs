using UnityEngine;

public class HypnoPeashooter : Shooter
{

    protected override int GetBulletType() => 153;

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null) shoot = Port41BulletHelper.FindChildRecursive(transform, "Shoot");
        this.SetAttributeCountdown(15f);
    }

    protected override GameObject FireShot()
    {
        Vector3 pos = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        GameObject obj = Port41BulletHelper.SpawnBullet(pos.x + 0.1f, pos.y, thePlantRow, GetBulletType(), 0, attackDamage);
        if (obj != null && obj.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return obj;
    }
}
