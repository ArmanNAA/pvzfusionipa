using System.Collections.Generic;
using UnityEngine;

public class PotatoPuff : SmallPuff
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
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.5f;
    }

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        const int potatoPuffProjectile = 92;
        const int shortStraightFlight = 3;
        if (board == null || GameAPP.bulletPrefab[potatoPuffProjectile] == null) return null;

        Transform muzzle = transform.Find("Shoot") ?? transform.Find("shoot");
        Vector3 position = muzzle != null ? muzzle.position
            : transform.position + new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f);
        GameObject shot = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow,
            potatoPuffProjectile, shortStraightFlight, attackDamage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;
        GameAPP.PlaySound(57, 0.5f, 1f);
        return shot;
    }

    protected override GameObject FireShot() => FirePortBullet();

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        attributeCountdown = 8f;
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, thePlantRow);
        foreach (var p in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (p != null && p.thePlantHealth < p.thePlantMaxHealth) p.Recover(40);
        }
    }
    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        AoeDamage.SmallBombPotato(transform.position, 2.2f, LayerMask.GetMask("Zombie"), thePlantRow, 1800, thePlantType);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(8, transform.position, thePlantRow);
        GameAPP.PlaySound(47, 0.5f, 1f);
    }
    public virtual void Shoot1()
    {
        if (GameAPP.theGameStatus == 0) FirePortBullet();
    }
}
