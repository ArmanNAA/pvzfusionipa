using UnityEngine;

public class Bullet_kernal : Bullet_cabbage
{
    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        GameAPP.PlaySound(Random.Range(98, 100), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        GameAPP.PlaySound(Random.Range(98, 100), 0.5f, 1f);
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
            target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        Die();
    }
}
