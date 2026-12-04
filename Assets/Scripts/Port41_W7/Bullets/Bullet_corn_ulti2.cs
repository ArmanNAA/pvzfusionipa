using UnityEngine;

public class Bullet_corn_ulti2 : Bullet_corn_ulti
{
    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        GameAPP.PlaySound(Random.Range(98, 100), 0.5f, 1f);
        target.TakeSourcedDamage(DamageType.IceShieldless, Damage + 5 * target.PoisonLevel, fromType);
        target.AddfreezeLevel(5);
        target.AddPoisonLevel();
        Die();
    }
}
