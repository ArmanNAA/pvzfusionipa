using System.Collections.Generic;
using UnityEngine;

public class Bullet_cabbageMelon : Bullet_sunCabbage
{
    protected override bool PierceLobbedImpact => true;
    protected override int InitialPenetrationLimit => 2;

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        ResolveSplash(null, theBulletRow);
        Die();
    }

    public void AttackOtherZombie(Zombie targetZombie, int damageType = 1)
    {
        var targets = new HashSet<Zombie>();
        Vector2 center = (Vector2)transform.position + Vector2.down * 0.5f;
        foreach (Collider2D contact in Physics2D.OverlapCircleAll(center, 1.5f, zombieLayer))
        {
            if (contact != null && contact.TryGetComponent<Zombie>(out var target) && target != targetZombie
                && Mathf.Abs(target.theZombieRow - theBulletRow) <= 1
                && Lawnf.InPcLandStatus(target.theStatus) && !target.isMindControlled)
            {
                targets.Add(target);
            }
        }

        int splashDamage = Mathf.Max(20, theBulletDamage / 2);
        foreach (Zombie target in targets)
        {
            if (target != null)
                target.TakeSourcedDamage((DamageType)damageType, splashDamage, fromType);
        }
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;

        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.Shieldless, Damage, fromType);
        ResolveSplash(target, target.theZombieRow);
        BounceAfterHit(horizontalScale: 0.5f);
    }

    private void ResolveSplash(Zombie target, int row)
    {
        CreateParticle.SetParticle(55, transform.position, row);
        AttackOtherZombie(target, 1);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
    }
}
