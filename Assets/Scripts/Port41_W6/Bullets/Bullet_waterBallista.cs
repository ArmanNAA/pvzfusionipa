using UnityEngine;

public class Bullet_waterBallista : Bullet_spruceBallista
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        PlaySound(target);

        var spray = target.GetComponent<WaterSpray>();
        if (spray == null) spray = target.gameObject.AddComponent<WaterSpray>();
        spray.liveTimer = 5f;
        spray.Active();
        ArmBomb(target, 108, fromType);
    }
}
