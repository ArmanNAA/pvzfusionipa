using System.Collections.Generic;
using UnityEngine;

public class IceSeaShroom : Plant
{
    public void Eat() => anim.SetTrigger("eat");

    public void AnimEat()
    {
        Vector2 center = shadow.transform.position;
        var seen = new HashSet<Zombie>();
        foreach (var hit in Physics2D.OverlapCircleAll(center, 2f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target) || target.isMindControlled
                || Mathf.Abs(target.theZombieRow - thePlantRow) > 1 || !Lawnf.InPcLandStatus(target.theStatus)
                || !seen.Add(target)) continue;
            target.TakeSourcedDamage(DamageType.IceAll, 20, (MixData.PlantType)thePlantType);
            target.SetFreeze(4f);
        }
        ParticleManager.Instance?.SetParticle(85, center + Vector2.up * 0.5f, thePlantRow);
    }
}
