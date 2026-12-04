using UnityEngine;

public class IceSpark : IceDoomBullet
{
    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (IsDestructionRequested || !BulletHitFilter.TryResolveZombie(collision, out var target)
            || !BulletHitFilter.CanHit(this, target))
            return;

        HitResolvedZombie(target);
    }

    protected override void HitResolvedZombie(Zombie target)
    {
        int hitLimit = Lawnf.TravelAdvanced(AdvBuff.势如破竹) ? int.MaxValue : 3;
        if (hitTimes >= hitLimit || !TryRecordDistinctHit(target.gameObject)) return;
        hitTimes++;
        HitZombie(target.gameObject);
        if (hitTimes >= hitLimit) Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        ParticleManager.Instance?.SetParticle(ParticleType.SnowPeaSplat, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        ApplyIceSparkHit(this, target);
        PlaySound(target);
    }

    internal static void ApplyIceSparkHit(Bullet bullet, Zombie target)
    {
        bool unchilled = !target.HasBuff(EffectType.Cold);
        target.AddfreezeLevel(5);
        target.SetCold(1f);
        int damage = bullet.Damage;
        if (target.isFrozen || unchilled)
            damage *= Lawnf.TravelAdvanced(11) ? 12 : 4;

        if (Lawnf.TravelAdvanced(AdvBuff.势如破竹)
            && bullet.HitMoveWay != BulletMoveWay.Free && bullet.hitTimes <= 5)
        {
            Split(bullet, 15f);
            Split(bullet, -15f);
        }

        ParticleManager.Instance?.SetParticle(ParticleType.SnowPeaSplat, bullet.transform.position, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.IceAll, damage, bullet.fromType);
    }

    private static void Split(Bullet source, float angle)
    {
        Vector3 origin = source.transform.position;
        var instance = CreateBullet.Instance?.SetBullet(origin.x, origin.y, source.theBulletRow,
            source.theBulletType, (int)BulletMoveWay.Free);
        if (instance == null || !instance.TryGetComponent<Bullet>(out var fragment)) return;

        fragment.OnMoveWayChanged(BulletMoveWay.Free);
        fragment.Damage = source.Damage + (int)(source.hitTimes * source.Damage * 0.2f);
        fragment.fromType = source.fromType;
        fragment.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        fragment.currentDireciton = fragment.transform.right;
        if (fragment.shadow != null) fragment.shadow.transform.rotation = Quaternion.identity;
    }
}
