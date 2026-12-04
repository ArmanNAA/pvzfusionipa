using System.Collections.Generic;
using UnityEngine;

public class Bullet_ironPea_air : Bullet
{
    private bool impactResolved;

    public void Bomb(int row)
    {
        if (impactResolved || IsDestructionRequested) return;
        impactResolved = true;

        var lawn = GetComponentInParent<Board>();
        GameAPP.PlaySound(40, 0.2f, 1f);
        CreateParticle.SetParticle(111, transform.position, row);

        bool enhanced = Lawnf.TravelAdvanced(25);
        int damage = enhanced ? theBulletDamage * 3 : theBulletDamage;
        var hit = new HashSet<Zombie>();
        foreach (var contact in Physics2D.OverlapCircleAll(transform.position, 1.5f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(contact, out var target) || target.isMindControlled
                || (lawn != null && target.board != lawn)
                || target.theStatus != (int)ZombieStatus.Flying || target.IsAwaitingVisibleEntrance
                || Mathf.Abs(target.theZombieRow - row) > 1 || !hit.Add(target))
                continue;

            target.TakeSourcedDamage(DamageType.Explode, damage, fromType);
            target.KnockBack(enhanced ? 0.2f : 0.1f, 1);
        }
    }

    public override void HitLand()
    {
        Bomb(theBulletRow);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        int row = zombie != null && zombie.TryGetComponent<Zombie>(out var target) ? target.theZombieRow : theBulletRow;
        Bomb(row);
        Die();
    }
}
