using UnityEngine;

public class Bullet_doomCactus : Bullet_pierce
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        ParticleManager.Instance?.SetParticle(ParticleType.DoomSplat, transform.position, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        PlaySound(target);
        target.SetEmbered();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        ParticleManager.Instance?.SetParticle(ParticleType.DoomSplat, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
