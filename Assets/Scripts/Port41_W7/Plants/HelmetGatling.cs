using System.Collections.Generic;
using UnityEngine;

public class HelmetGatling : Shooter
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
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    private int shotsSinceHelmet;

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        if (board == null || GameAPP.theGameStatus != 0 || CreateBullet.Instance == null)
            return null;

        int type = (int)CreateBullet.BulletType.IronPea;
        if (++shotsSinceHelmet == 12)
        {
            shotsSinceHelmet = 0;
            type = 168;
        }

        var muzzle = transform.Find("GatlingPea_head/Shoot");
        var position = Port41BulletHelper.GetShootOrigin(transform, muzzle,
            new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f));
        var shot = CreateBullet.Instance.SetBullet(position.x + 0.1f, position.y, thePlantRow, type, 0);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return shot;
    }

    protected override GameObject FireShot() => FirePortBullet();
}
