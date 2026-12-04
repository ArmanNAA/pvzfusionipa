using UnityEngine;

public class Bullet_kernal_jala : Bullet_cabbage
{
    protected override void HitZombie(GameObject zombie)
    {
        GameAPP.PlaySound(Random.Range(98, 100), 0.5f, 1f);
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
        {
            target.SetJalaed();
            target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        }

        Die();
    }

    public override void HitLand()
    {
        GameAPP.PlaySound(Random.Range(98, 100), 0.5f, 1f);
        Die();
    }
}
