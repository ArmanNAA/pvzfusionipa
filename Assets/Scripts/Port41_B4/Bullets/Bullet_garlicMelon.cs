using UnityEngine;

public class Bullet_garlicMelon : Bullet_melon
{
    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        ParticleManager.Instance?.SetParticle(58, transform.position, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.NormalAll, Damage + 20 * target.PoisonLevel, fromType);
        target.AddPoisonLevel();
        AttackOtherZombie(target);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }

    protected override void SplashEffect(Zombie splashed, float splashDuration)
    {
        if (splashed != null && splashed.theHealth > 0 && !splashed.beforeDying)
            splashed.AddPoisonLevel();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        ParticleManager.Instance?.SetParticle(58, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        AttackOtherZombie(null);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }
}
