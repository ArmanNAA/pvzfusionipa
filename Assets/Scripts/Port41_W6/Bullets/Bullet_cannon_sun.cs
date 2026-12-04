using System.Collections.Generic;
using UnityEngine;

public class Bullet_cannon_sun : Bullet_cannon
{
    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        Vector3 center = transform.position + Vector3.up * 0.5f;
        ScreenShake.TriggerShake(0.15f);
        GameAPP.PlaySound(40, 0.5f, 1f);
        CreateParticle.SetParticle((int)ParticleType.BombCloud_blue, center, theBulletRow);

        var damaged = new HashSet<Zombie>();
        foreach (var contact in Physics2D.OverlapCircleAll(center, 2f, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(contact, out var target)
                && !target.isMindControlled && target.theStatus != 1 && damaged.Add(target))
                target.TakeSourcedDamage(DamageType.Carred, theBulletDamage, fromType);
        }

        CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.BigSun, 0, center);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
        {
            target.TakeSourcedDamage(HitDamageType, theBulletDamage, fromType);
            PlaySound(target);
        }
        Die();
    }
}
