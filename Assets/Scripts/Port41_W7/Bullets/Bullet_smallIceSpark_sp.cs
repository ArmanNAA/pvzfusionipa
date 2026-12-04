using UnityEngine;

public class Bullet_smallIceSpark_sp : Bullet_iceSpark
{
    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = int.MaxValue;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        if (target.HasBuff(EffectType.Freeze))
        {
            target.ClearFreeze();
            target.RemoveBuff((int)EffectType.Freeze);
            int damage = (int)System.Math.Min(int.MaxValue, (long)theBulletDamage * 4);
            target.TakeSourcedDamage(DamageType.IceShieldless, damage, fromType);
        }
        else if (target.HasBuff(EffectType.Cold))
        {
            target.SetFreeze(4f);
            target.TakeSourcedDamage(DamageType.IceShieldless, theBulletDamage, fromType);
        }

        PlaySound(target);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        ParticleManager.Instance?.SetParticle(ParticleType.SnowPeaSplat, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
