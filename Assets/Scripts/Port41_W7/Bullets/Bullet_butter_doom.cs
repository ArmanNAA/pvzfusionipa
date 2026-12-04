using UnityEngine;

public class Bullet_butter_doom : Bullet_butter
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        PlayImpact(target.theZombieRow);
        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        target.Buttered(4f, true);
        Die();
        target.SetEmbered();
    }

    public override void HitLand()
    {
        PlayImpact(theBulletRow);
        Die();
    }

    private void PlayImpact(int row)
    {
        GameAPP.PlaySound(100, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(27, transform.position, row);
    }
}
