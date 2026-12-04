using System.Collections.Generic;
using UnityEngine;

public class GarlicSquash : Squash
{
    protected override void AnimMove()
    {
        base.AnimMove();
        var seen = new HashSet<Zombie>();
        Vector2 center = shadow.transform.position + Vector3.right * 0.5f;
        foreach (var hit in Physics2D.OverlapBoxAll(center, range, 0f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target) || target.isMindControlled || !seen.Add(target)
                || target.theZombieRow != thePlantRow || !Lawnf.InPcLandStatus(target.theStatus)) continue;
            target.Garliced();
            if (TypeMgr.IsDriverZombie((ZombieType)target.theZombieType) || TypeMgr.IsGargantuar(target.theZombieType)
                || target.CurrentAllHealth >= attackDamage) continue;
            target.Scared(8f);
            target.SetPoison(10f);
        }
    }

    protected override void ActionOnZombie(Zombie target, int damage)
    {
        base.ActionOnZombie(target, damage);
        target.SetPoison(10f);
    }
}
