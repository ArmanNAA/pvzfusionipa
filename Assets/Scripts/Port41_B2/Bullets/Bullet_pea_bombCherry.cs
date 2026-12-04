using UnityEngine;

public class Bullet_pea_bombCherry : Bullet_pea_threeCherry
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            Die();
            return;
        }

        target.TakeSourcedDamage(DamageType.Explode, Mathf.Max(40, theBulletDamage), fromType);
        TimeBomb existing = target.GetComponentInChildren<TimeBomb>();
        if (existing != null)
            existing.Charge(theBulletDamage);
        else
            SetBomb(target);

        PlaySound(target);
        Die();
    }
}
