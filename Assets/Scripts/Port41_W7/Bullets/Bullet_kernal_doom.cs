using UnityEngine;

public class Bullet_kernal_doom : Bullet_kernal
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        GameAPP.PlaySound(Random.Range(98, 100), 0.5f, 1f);
        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        Die();
        target.SetEmbered();
    }
}
