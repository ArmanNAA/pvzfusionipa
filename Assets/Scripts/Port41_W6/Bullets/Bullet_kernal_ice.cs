using UnityEngine;

public class Bullet_kernal_ice : Bullet_kernal
{
    protected override void HitZombie(GameObject zombie)
    {
        GameAPP.PlaySound(Random.Range(98, 100), 0.5f, 1f);
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
        {
            int damage = target.HasBuff(EffectType.Freeze) ? theBulletDamage * 4 : theBulletDamage;
            target.TakeSourcedDamage(DamageType.IceShieldless, damage, fromType);
            target.AddfreezeLevel(10);
        }

        Die();
    }
}
