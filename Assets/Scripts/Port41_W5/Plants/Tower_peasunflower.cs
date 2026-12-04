using UnityEngine;

public class Tower_peasunflower : TowerPlant
{
    public float attackTimer;
    public float attackInterval;

    private int shotsSinceReward;

    public override void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        switch (towerUpgradeType)
        {
            case TowerUpgradeType.Upgraded:
                AddDamage(0.2f);
                SetSpeed(attackSpeed + 0.2f);
                break;
            case TowerUpgradeType.BranchA:
                AddDamage(2f);
                break;
            case TowerUpgradeType.BranchB:
                SetSpeed(attackSpeed + 1f);
                break;
        }
        base.Upgrade(towerUpgradeType);
    }

    public override void Upgrade() => Upgrade(TowerUpgradeType.Upgraded);

    public override void AnimShoot()
    {
        if (board == null) return;
        bool shootLeft = TowardsMoveWay == BulletMoveWay.Left;
        Vector3 offset = new Vector3(shootLeft ? -0.45f : 0.45f, 0.35f);
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, transform.Find("shoot"), offset);
        var projectile = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow,
            (int)CreateBullet.BulletType.SmallSun, (int)BulletMoveWay.MoveRight, Damage);
        if (projectile == null || !projectile.TryGetComponent<Bullet>(out var bullet)) return;

        bullet.Damage = Damage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        if (shootLeft) projectile.transform.Rotate(0f, 180f, 0f);
        shotsSinceReward++;
        bool producesSun = shotsSinceReward == 3;
        if (producesSun) shotsSinceReward = 0;
        if (bullet is SmallSun sun) sun.ConfigureTowerShot(producesSun);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }
}
