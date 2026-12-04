using UnityEngine;

public class GatlingPea : Shooter
{
    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;
        Transform head = transform.Find("GatlingPea_head");
        Transform muzzle = head != null && head.childCount > 0 ? head.GetChild(0) : transform;
        Vector3 position = muzzle.position;
        GameObject shot = CreateBullet.Instance.SetBullet(position.x + 0.1f, position.y, thePlantRow,
            (int)CreateBullet.BulletType.Pea, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(Random.Range(3, 5));
        return bullet;
    }
}
