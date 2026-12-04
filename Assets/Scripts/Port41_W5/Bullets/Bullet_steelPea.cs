using UnityEngine;

public class Bullet_steelPea : Bullet
{
    protected virtual ParticleType ImpactParticle => ParticleType.SteelPeaSplat;

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z)) { base.HitZombie(zombie); return; }
        z.TakeDamage(0, theBulletDamage);
        EmitImpact(z.theZombieRow);
        PlaySound(z);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        EmitImpact(theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected void EmitImpact(int row)
    {
        ParticleManager.Instance?.SetParticle(ImpactParticle, transform.position, row);
    }
}
