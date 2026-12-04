using UnityEngine;

public class Bullet_pea_garlic : Bullet
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z)) { base.HitZombie(zombie); return; }
        PlaySound(z);
        CreateParticle.SetParticle(57, transform.position, z.board?.VisualRow(z.theZombieRow) ?? z.theZombieRow);
        z.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        z.AddPoisonLevel();
        if (z.HasBuff(EffectType.Poison)) Miasma.SetMiasma(z.Position, z.theZombieRow, z.board ?? Board.Instance);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(ParticleType.Splat_white, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        Die();
    }
}
