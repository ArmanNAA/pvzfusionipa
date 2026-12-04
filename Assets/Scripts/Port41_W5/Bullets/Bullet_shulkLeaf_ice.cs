using UnityEngine;

public class Bullet_shulkLeaf_ice : Bullet_shulkLeaf
{
    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = 2;
    }

    public virtual void KeepHiting(Zombie zombie)
    {
        if (!BulletHitFilter.CanHitZombie(this, zombie, sameLane: false, allowAirborne: true)) return;
        zombie.SetCold(15f);
        zombie.AddfreezeLevel(1);
        if (Random.Range(0, 3) == 0)
            ParticleManager.Instance?.SetParticle(24, transform.position, zombie.theZombieRow);
        zombie.TakeSourcedDamage(DamageType.NormalAll, theBulletDamage, fromType);
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        if (theMovingWay == (int)BulletMoveWay.Spin)
        {
            KeepHiting(target);
            return;
        }

        PlaySound(target);
        if (hitTimes == 1)
        {
            target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
            SpawnSpinLeaf(target.theZombieRow);
            target.SetCold(15f);
            target.AddfreezeLevel(20);
            return;
        }

        ParticleManager.Instance?.SetParticle(24, transform.position, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        target.SetCold(15f);
        target.AddfreezeLevel(20);
    }

    private void SpawnSpinLeaf(int row)
    {
        if (!GameAPP.bulletPrefab.TryGetValue(theBulletType, out _)) return;

        Vector3 position = transform.position;
        var shot = Port41BulletHelper.SpawnBullet(position.x + 0.5f, position.y, row, theBulletType,
            (int)BulletMoveWay.Spin, theBulletDamage);
        if (shot == null || !shot.TryGetComponent<Bullet_shulkLeaf_ice>(out var leaf)) return;

        leaf.theBulletDamage = theBulletDamage;
        leaf.fromType = fromType;
        leaf.maxDistinctHits = 100000000;
        GameAPP.delayAction?.SetAction(() => { if (leaf != null) leaf.Die(); }, 1.5f);
    }
}
