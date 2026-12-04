using UnityEngine;

public class Bullet_puff : Puff
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        CreateParticle.SetParticle(17, transform.position, theBulletRow);
        PlaySound(target);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        CreateParticle.SetParticle(17, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
