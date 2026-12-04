using System.Collections.Generic;
using UnityEngine;

public class GarlicPea : PeaShooter
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 15f;
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        if (board == null) return null;
        Transform shootTr = transform.Find("Shoot") ?? transform.Find("shoot");
        Vector3 position = shootTr != null ? shootTr.position
            : transform.position + new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f);
        int damage = attackDamage;
        GameObject shot = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow, 177, 0, damage);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = damage;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return shot;
    }

    protected override GameObject FireShot() => FirePortBullet();
}
