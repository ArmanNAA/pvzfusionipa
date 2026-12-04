using System.Collections.Generic;
using UnityEngine;

public class Bullet_passionFruit : Bullet
{
    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested || zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;
        GameAPP.PlaySound(40, .2f, 1f);
        ParticleManager.Instance?.SetParticle(102, transform.position, theBulletRow);
        if (theBulletType != 131)
            target.TakeSourcedDamage(DamageType.NormalAll, Damage + (int)(target.theFirstArmorHealth * .2f), fromType);
        else
        {
            Vector2 center = target.TryGetComponent<Collider2D>(out var collider) ? collider.bounds.center : target.transform.position;
            var hits = new HashSet<Zombie>();
            foreach (var hit in Physics2D.OverlapCircleAll(center, 1.5f, zombieLayer))
            {
                if (!BulletHitFilter.TryResolveZombie(hit, out var nearby) || nearby.isMindControlled
                    || Mathf.Abs(nearby.theZombieRow - target.theZombieRow) > 1
                    || nearby.theStatus is 3 or 7 or 9 or 10 or 12 or 16 or 20 or 21 or 22 || !hits.Add(nearby)) continue;
                // PC applies each contact's extra hit to the original impact target.
                target.TakeSourcedDamage(DamageType.MaxDamage, Damage + (int)(target.theFirstArmorHealth * .2f), fromType);
                target.BeSmall(.7f);
            }
        }
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        ParticleManager.Instance?.SetParticle(102, transform.position, theBulletRow);
        base.HitLand();
    }
}
