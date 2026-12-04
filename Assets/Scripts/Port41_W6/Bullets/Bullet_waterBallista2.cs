using UnityEngine;

public class Bullet_waterBallista2 : Bullet_spruceBallista
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        target.Buttered(15f);
        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        PlaySound(target);
        ArmBomb(target, 108, fromType);
    }
}
