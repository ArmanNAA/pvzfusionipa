using UnityEngine;

public class Bullet_spruceBallista : Bullet_pierce
{
    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = 3;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        PlaySound(target);
        ArmBomb(target, 107, (MixData.PlantType)0);
    }

    protected void ArmBomb(Zombie target, int particle, MixData.PlantType source)
    {
        if (target == null) return;
        var bomb = target.gameObject.AddComponent<BallistaBomb>();
        bomb.zombie = target;
        bomb.damage = theBulletDamage;
        bomb.particleType = (ParticleType)particle;
        bomb.fromType = source;
        bomb.timer = 0.3f;
    }

    public virtual void HitBlock()
    {
        if (IsDestructionRequested) return;
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        if (++hitTimes >= maxDistinctHits) Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
