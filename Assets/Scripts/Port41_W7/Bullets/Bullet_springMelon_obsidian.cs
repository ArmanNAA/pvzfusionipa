using System.Collections.Generic;
using UnityEngine;

public class Bullet_springMelon_obsidian : Bullet_springMelon
{
    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        Board owner = GetComponentInParent<Board>();
        if (owner == null) owner = Board.Instance;

        int damage = theBulletDamage;
        if (owner != null)
        {
            foreach (Plant plant in Lawnf.GetAllPlants(owner))
                if (plant != null && (plant.isPot || plant.isLily))
                    damage += theBulletDamage;
        }

        var hitZombies = new HashSet<Zombie>();
        Vector2 center = transform.position + Vector3.up * 0.5f;
        foreach (Collider2D contact in Physics2D.OverlapCircleAll(center, 1.5f, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(contact, out var target) &&
                target.board == owner && Lawnf.InLandStatus(target) && hitZombies.Add(target))
                target.TakeDamage((int)DamageType.RealDamage, damage);
        }

        ParticleManager.Instance?.SetParticle(150, transform.position + Vector3.up * 0.2f, theBulletRow);
        GameAPP.PlaySound(40, 0.5f, 1f);
        Die();
    }
}
