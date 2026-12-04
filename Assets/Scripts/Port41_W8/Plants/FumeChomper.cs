using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FumeChomper : PeaChomper
{
    protected override bool ShouldUpdateShooting => true;

    private Collider2D[] FumeHits()
    {
        Transform muzzle = transform.Find("Shoot") ?? transform;
        return Physics2D.OverlapBoxAll((Vector2)muzzle.position + Vector2.right * 3.5f,
            new Vector2(7f, 5f), 0f, zombieLayer);
    }

    private bool IsFumeTarget(Collider2D hit, out Zombie target)
    {
        return BulletHitFilter.TryResolveZombie(hit, out target) && target.theZombieRow == thePlantRow
            && !target.isMindControlled && !target.beforeDying && !target.IsAwaitingVisibleEntrance
            && Lawnf.InPcLandStatus(target.theStatus);
    }

    protected override GameObject SearchZombie()
    {
        foreach (var hit in FumeHits())
            if (IsFumeTarget(hit, out var target)) return target.gameObject;
        return null;
    }

    public override GameObject AnimShoot()
    {
        if (board == null) return null;
        StartCoroutine(Attack());
        Transform muzzle = transform.Find("Shoot") ?? transform;
        ParticleManager.Instance?.SetParticle(attributeCountdown > 0f ? 162 : 130, muzzle.position, thePlantRow);
        GameAPP.PlaySound(58);
        return null;
    }

    private IEnumerator Attack()
    {
        yield return new WaitForSeconds(0.1f);
        bool chewing = attributeCountdown > 0f;
        var hitTargets = new HashSet<Zombie>();
        foreach (var hit in FumeHits())
        {
            if (!IsFumeTarget(hit, out var target) || !hitTargets.Add(target)) continue;
            target.TakeSourcedDamage(DamageType.MaxDamage, attackDamage * (chewing ? 2 : 1),
                (MixData.PlantType)thePlantType);
            if (chewing) target.KnockBack(0.2f, 1);
        }
        if (hitTargets.Count != 0) GameAPP.PlaySound(Random.Range(0, 3));
    }
}
