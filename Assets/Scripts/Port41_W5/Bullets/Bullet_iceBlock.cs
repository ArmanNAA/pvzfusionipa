using UnityEngine;

public class Bullet_iceBlock : Bullet_cabbage
{
    protected override void HitZombie(GameObject contact)
    {
        if (IsDestructionRequested || contact == null || !contact.TryGetComponent<Zombie>(out var target)) return;

        ResolveIceBlockHit(target, DamageType.IceShieldless);
    }

    protected void ResolveIceBlockHit(Zombie target, DamageType type)
    {
        target.AddfreezeLevel(40);
        target.TakeSourcedDamage(type, Damage * (target.freezeSpeed == 0f ? 8 : 2), fromType);
        target.SetCold(15f);
        CreateParticle.SetParticle(24, transform.position, theBulletRow);
        PlaySound(target);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        CreateParticle.SetParticle(24, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
