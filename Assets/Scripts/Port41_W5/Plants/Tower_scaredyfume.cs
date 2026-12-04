using UnityEngine;

public class Tower_scaredyfume : TowerPlant
{
    public float attackTimer;
    public float attackInterval;

    private float attackRange = 7f;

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
                AddDamage(1f);
                attackRange *= 2f;
                break;
        }
        base.Upgrade(towerUpgradeType);
    }

    public override void Upgrade() => Upgrade(TowerUpgradeType.Upgraded);

    public override void Shoot()
    {
        bool usePuff = upgradeType == TowerUpgradeType.BranchA;
        if (!usePuff)
        {
            foreach (var zombie in Lawnf.GetAllZombies(board))
            {
                if (!FumeCheckZombie(zombie)) continue;
                usePuff = true;
                break;
            }
        }
        if (anim != null)
            anim.SetTrigger(usePuff ? "shoot" : "shoot2");
        else if (usePuff)
            AnimShoot();
        else
            AnimShoot2();
    }

    public override void AnimShoot()
    {
        if (board == null) return;
        bool shootLeft = TowardsMoveWay == BulletMoveWay.Left;
        Vector3 offset = new Vector3(shootLeft ? -0.45f : 0.45f, 0.35f);
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, transform.Find("shoot"), offset);
        var projectile = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow,
            (int)CreateBullet.BulletType.Puff, (int)BulletMoveWay.MoveRight, Damage);
        if (projectile == null || !projectile.TryGetComponent<Bullet>(out var bullet)) return;

        bullet.Damage = Damage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        if (shootLeft) projectile.transform.Rotate(0f, 180f, 0f);
        GameAPP.PlaySound(57, 0.5f, 1f);
    }

    public virtual void AnimShoot2()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        bool shootLeft = TowardsMoveWay == BulletMoveWay.Left;
        Vector3 offset = new Vector3(shootLeft ? -0.45f : 0.45f, 0.35f);
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, transform.Find("shoot"), offset);
        var effect = CreateParticle.SetParticle(ParticleType.Fume, origin, board.VisualRow(thePlantRow));
        if (effect != null) effect.transform.rotation = Quaternion.Euler(0f, shootLeft ? 270f : 90f, 0f);

        GameAPP.PlaySound(58, 0.5f, 1f);
        AttackZombie();
    }

    private bool FumeCheckZombie(Zombie zombie)
    {
        if (!Lawnf.InLandStatus(zombie) || zombie.theZombieRow != thePlantRow
            || zombie.IsAwaitingVisibleEntrance || zombie.theHealth <= 0)
            return false;
        float dx = zombie.transform.position.x - transform.position.x;
        float distance = TowardsMoveWay == BulletMoveWay.Left ? -dx : dx;
        return distance > 0f && distance < attackRange;
    }

    public virtual void FumeCheckZombie() => AttackZombie();

    public virtual void AttackZombie()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        foreach (var zombie in Lawnf.GetAllZombies(board))
        {
            if (FumeCheckZombie(zombie))
                zombie.TakeSourcedDamage(DamageType.MaxDamage, Damage, (MixData.PlantType)thePlantType);
        }
    }
}
