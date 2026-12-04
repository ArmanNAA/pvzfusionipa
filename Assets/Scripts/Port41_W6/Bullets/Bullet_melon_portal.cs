using System.Collections.Generic;
using UnityEngine;

public class Bullet_melon_portal : Bullet_melon
{
    public override void HitLand()
    {
        ParticleManager.Instance?.SetParticle(125, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        Attack(theBulletRow);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }

    public void Attack(int row)
    {
        Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, 1.5f, zombieLayer);
        var hitZombies = new HashSet<Zombie>();
        foreach (Collider2D col in cols)
        {
            if (BulletHitFilter.TryResolveZombie(col, out var z) && !z.isMindControlled && z.theStatus != 1
                && Mathf.Abs(z.theZombieRow - row) <= 1
                && Lawnf.ThrowLandStatus(z.theStatus) && hitZombies.Add(z))
            {
                z.TakeDamage(4, Mathf.Max(20, theBulletDamage / 2));
                if (!z.HasBuff(EffectType.Cold)) z.SetCold(4f);
            }
        }
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z)) { HitLand(); return; }
        z.TakeDamage(4, theBulletDamage);
        Attack(theBulletRow);
        ParticleManager.Instance?.SetParticle(125, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        PlaySound(z);
        CabbageFume.RelayLobImpact(this, z.board);
        Die();
    }
}
