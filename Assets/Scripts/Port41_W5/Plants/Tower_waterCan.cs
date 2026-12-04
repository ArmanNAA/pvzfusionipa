using UnityEngine;

public class Tower_waterCan : TowerPlant
{
    private const int WaterCanBullet = 164;

    public float attackTimer;
    public float attackInterval;

    internal int PendingWaters { get; private set; }
    internal Vector3 ShootOrigin => Port41BulletHelper.GetShootOrigin(
        transform, transform.Find("shoot"), new Vector3(0.45f, 0.35f));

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

    protected override bool CheckGrave() => false;

    protected override bool CheckZombie(Zombie zombie)
    {
        return zombie != null && zombie.theStatus != 1 && !zombie.isMindControlled
            && !zombie.IsAwaitingVisibleEntrance && zombie.theHealth > 0
            && Mathf.Abs(Lawnf.GetColumnFromX(zombie.transform.position.x) - thePlantColumn) <= 2
            && Mathf.Abs(zombie.theZombieRow - thePlantRow) <= 2;
    }

    public virtual void CheckZombie() => SearchZombie();

    public override void AnimShoot()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        Vector3 origin = ShootOrigin;
        Zombie nearest = null;
        float distance = float.PositiveInfinity;
        foreach (var zombie in Lawnf.GetAllZombies(board))
        {
            if (!CheckZombie(zombie)) continue;
            float candidateDistance = ((Vector2)(zombie.transform.position - origin)).sqrMagnitude;
            if (candidateDistance >= distance) continue;
            nearest = zombie;
            distance = candidateDistance;
        }

        if (nearest != null && GameAPP.bulletPrefab[WaterCanBullet] != null)
        {
            var projectile = Port41BulletHelper.SpawnBullet(origin.x, origin.y, nearest.theZombieRow,
                WaterCanBullet, (int)BulletMoveWay.Throw, Damage);
            if (projectile != null && projectile.TryGetComponent<Bullet_watercan>(out var drop))
            {
                drop.BeginTowerShot(this, nearest, upgradeType == TowerUpgradeType.BranchB);
                GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
            }
        }

        if (PendingWaters <= 0) return;
        PendingWaters--;
        if (anim != null) anim.SetTrigger("shoot");
    }

    internal void ReceiveWaterProjectile()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;
        PendingWaters++;
        if (anim != null) anim.SetTrigger("shoot");
        thePlantAttackCountDown = thePlantAttackInterval * Random.Range(0.95f, 1.05f);
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<Bullet_watercan>(out var drop))
            drop.TryReachCan(this);
    }
}
