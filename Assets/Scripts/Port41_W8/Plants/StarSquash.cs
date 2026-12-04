using System.Collections.Generic;
using UnityEngine;

public class StarSquash : Squash
{
    private static readonly Vector2[] OuterStrikes =
    {
        new Vector2(-1f, 0.5f), new Vector2(-1f, -0.5f),
        new Vector2(1f, 0.5f), new Vector2(1f, -0.5f)
    };

    private readonly HashSet<Zombie> hit = new HashSet<Zombie>();

    protected override void AttackZombie()
    {
        if (board == null || shadow == null) return;

        Vector2 impact = shadow.transform.position;
        base.AttackZombie();
        ParticleManager.Instance?.SetParticle(160, impact, thePlantRow);
        int damage = attackDamage;
        var source = (MixData.PlantType)thePlantType;

        foreach (Vector2 offset in OuterStrikes)
        {
            hit.Clear();
            foreach (Collider2D contact in Physics2D.OverlapCircleAll(impact + offset, 1f, zombieLayer))
            {
                if (BulletHitFilter.TryResolveZombie(contact, out var target) && target.board == board
                    && Mathf.Abs(target.theZombieRow - thePlantRow) <= 1
                    && BulletHitFilter.CanHitGroundZombie(target) && hit.Add(target))
                    target.TakeSourcedDamage(DamageType.NormalAll, damage, source);
            }
        }
    }

    private void OnDrawGizmos()
    {
        if (shadow == null) return;
        Gizmos.color = new Color(1f, 0.92f, 0.016f, 0.75f);
        Gizmos.DrawWireSphere(shadow.transform.position, 1f);
        foreach (Vector2 offset in OuterStrikes)
            Gizmos.DrawWireSphere(shadow.transform.position + (Vector3)offset, 1f);
    }
}
