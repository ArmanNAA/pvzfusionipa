using System.Collections.Generic;
using UnityEngine;

public class Bullet_squash_doom : Bullet_squash
{
    protected override void AttackZombie()
    {
        ParticleManager.Instance?.SetParticle(27, transform.position, 11);
        GameAPP.PlaySound(70, 0.5f, 1f);
        Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, 1f, zombieLayer);
        var hitZombies = new HashSet<Zombie>();
        foreach (Collider2D col in cols)
        {
            if (BulletHitFilter.TryResolveZombie(col, out var z) && z.theZombieRow == theBulletRow
                && Lawnf.InLandStatus(z) && hitZombies.Add(z))
            {
                z.TakeDamage(0, Mathf.Max(300, theBulletDamage));
            }
        }
    }
}
