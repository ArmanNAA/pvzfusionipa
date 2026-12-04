using UnityEngine;

public class Bullet_fireCherry : Bullet
{
    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        FireZombie(zombie);
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        foreach (var bomb in target.GetComponentsInChildren<TimeBomb>())
        {
            if (bomb.zombie != target) continue;
            bomb.Charge(theBulletDamage);
            break;
        }
    }
}
