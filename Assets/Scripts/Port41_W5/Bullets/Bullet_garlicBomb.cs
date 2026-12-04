using System.Collections.Generic;
using UnityEngine;

public class Bullet_garlicBomb : Bullet
{
    public void AttackZombie()
    {
        Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, 1.5f, zombieLayer);
        var hitZombies = new HashSet<Zombie>();
        foreach (Collider2D col in cols)
        {
            if (BulletHitFilter.TryResolveZombie(col, out var z) && !z.isMindControlled
                && Mathf.Abs(z.theZombieRow - theBulletRow) <= 1
                && AoeDamage.InLandAoeRange(z.theStatus) && hitZombies.Add(z))
            {
                z.TakeDamage(0, Mathf.Max(50, theBulletDamage));
                z.SetPoison(8f);
                z.AddPoisonLevel();
            }
        }
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(78, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        AttackZombie();
        GameAPP.PlaySound(40, 0.3f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie) => HitLand();
}
