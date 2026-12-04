using UnityEngine;

public class Tower_starNut : TowerNut
{
    public float attackTimer;
    public float attackInterval;

    private Transform shootPoint;

    protected override void Awake()
    {
        base.Awake();
        shootPoint = transform.Find("Shoot");
    }

    public override void AttributeEvent()
    {
        if (upgradeType != TowerUpgradeType.BranchB) return;
        Recover(100);
        attributeCountdown = 3f;
    }

    public override void TakeDamage(int damage, IDamageMaker damageFrom, DamageType damageType = 0,
        MixData.PlantType reportType = (MixData.PlantType)(-1), bool fix = false)
    {
        base.TakeDamage(damage, damageFrom, damageType, reportType, fix);
        if (board == null) return;

        SetBullet(BulletMoveWay.Free, 30f);
        SetBullet(BulletMoveWay.Free, -30f);
        SetBullet(BulletMoveWay.Left, 180f);
        SetBullet(BulletMoveWay.Free, 90f);
        SetBullet(BulletMoveWay.Free, -90f);
    }

    public override void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        switch (towerUpgradeType)
        {
            case TowerUpgradeType.Upgraded:
                thePlantMaxHealth += 2000;
                thePlantHealth += 2000;
                break;
            case TowerUpgradeType.BranchA:
                thePlantMaxHealth *= 3;
                thePlantHealth *= 3;
                break;
            case TowerUpgradeType.BranchB:
                attributeCountdown = 1f;
                break;
        }

        UpdateText();
        ReplaceSprite();
        base.Upgrade(towerUpgradeType);
    }

    public override void Upgrade() => Upgrade(TowerUpgradeType.Upgraded);

    private void SetBullet(BulletMoveWay movingWay, float angle)
    {
        if (shootPoint == null) return;
        Vector3 position = shootPoint.position;
        int damage = (int)(attackDamage * basicDamage);
        // The old bullet loop translates straight shots along local right.
        GameObject shot = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow, 39, 0, damage);
        if (shot == null) return;

        shot.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        if (shot.TryGetComponent<Bullet_star>(out var star))
        {
            star.theBulletDamage = damage;
            star.InheritBackwardShot(movingWay == BulletMoveWay.Left);
        }
    }
}
