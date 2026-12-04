using System.Collections.Generic;
using UnityEngine;

public class SquashMelon : Melonpult
{
    protected override void Awake()
    {
        base.Awake();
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
    }

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        int type = GetBulletType();
        if (board == null || !GameAPP.bulletPrefab.TryGetValue(type, out _)) return null;

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, transform.Find("shoot"),
            new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f));
        GameObject targetObject = SearchZombie();
        Zombie target = targetObject != null ? targetObject.GetComponent<Zombie>() : null;
        float x = target != null ? (target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x)
            : origin.x + 6f;
        float ground = Mouse.Instance != null ? Mouse.Instance.GetLandY(x, thePlantRow) : Lawnf.GetBoxYFromRow(thePlantRow);
        int damage = attackDamage;
        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, type,
            (int)BulletMoveWay.Throw, damage);
        if (shot == null || !shot.TryGetComponent<Bullet_squashMelon>(out var projectile)) return shot;

        projectile.Damage = damage;
        projectile.fromType = (MixData.PlantType)thePlantType;
        projectile.parentPlant = gameObject;
        projectile.StartSquashThrow(new Vector2(x, ground + 0.5f), 1.8f, 0.75f);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return shot;
    }

    protected override int GetBulletType() => 186;

    protected override GameObject FireShot() => FirePortBullet();
}
