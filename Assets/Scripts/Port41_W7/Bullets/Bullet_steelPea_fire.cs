using UnityEngine;

public class Bullet_steelPea_fire : Bullet_steelPea
{
    protected override ParticleType ImpactParticle => ParticleType.SteelPeaSplat_fire;

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z)) { base.HitZombie(zombie); return; }
        z.TakeDamage(1, theBulletDamage);
        EmitImpact(z.theZombieRow);
        PlaySound(z);
        Die();
    }
}
