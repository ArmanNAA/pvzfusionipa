using UnityEngine;

public class Tower_peaPuff : TowerPlant
{
    public float attackTimer;
    public float attackInterval;

    public override void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        switch (towerUpgradeType)
        {
            case TowerUpgradeType.Upgraded:
                AddDamage(0.5f);
                break;
            case TowerUpgradeType.BranchA:
                AddDamage(1f);
                break;
            case TowerUpgradeType.BranchB:
                AddDamage(2f);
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
        bool firePea = upgradeType == TowerUpgradeType.BranchA;
        int bulletType = firePea ? (GameAPP.bulletPrefab[50] != null ? 50 : 19) : (int)CreateBullet.BulletType.PuffPea;
        var projectile = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, bulletType,
            (int)BulletMoveWay.MoveRight, Damage);
        if (projectile == null || !projectile.TryGetComponent<Bullet>(out var bullet)) return;

        bullet.Damage = Damage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        if (firePea && bulletType == 19)
        {
            bullet.isHot = true;
            bullet.fireLevel = 1;
        }
        if (shootLeft) projectile.transform.Rotate(0f, 180f, 0f);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }
}
