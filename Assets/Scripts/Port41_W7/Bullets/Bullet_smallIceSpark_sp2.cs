using UnityEngine;

public class Bullet_smallIceSpark_sp2 : Bullet_smallIceSpark_sp
{
    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = int.MaxValue;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        ApplyColdStrike(target);
        PlaySound(target);
        ApplyColdStrike(target);
        target.SetPoison(10f);
        target.BeSmall(0.7f);
        PlaySound(target);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        ParticleManager.Instance?.SetParticle(ParticleType.SnowPeaSplat, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    private void ApplyColdStrike(Zombie target)
    {
        int damage = theBulletDamage;
        if (target.HasBuff(EffectType.Freeze))
        {
            target.ClearFreeze();
            target.RemoveBuff((int)EffectType.Freeze);
            damage *= 4;
        }
        else if (target.HasBuff(EffectType.Cold))
        {
            target.SetFreeze(4f);
        }
        else
        {
            return;
        }

        target.TakeSourcedDamage(DamageType.IceShieldless, damage, fromType);
    }
}
