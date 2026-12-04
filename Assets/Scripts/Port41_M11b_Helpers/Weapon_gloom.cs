using System.Collections.Generic;
using UnityEngine;

public class Weapon_gloom : PlayerWeapon
{
    protected override void Shoot()
    {
        Vector2 origin = player != null && player.center != null ? (Vector2)player.center.position : (Vector2)transform.position;
        float radius = 2.6f + 0.35f * Mathf.Max(0, level - 1);
        int dmg = Mathf.Max(AttackDamage * 2, 60);
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, radius);
        HashSet<int> struck = new HashSet<int>();
        foreach (var c in hits)
        {
            if (c == null || !c.TryGetComponent<Zombie>(out var z) || z.theStatus == 1 || z.isMindControlled) continue;
            if (struck.Add(z.GetInstanceID())) z.TakeDamage(0, dmg);
        }
        if (ParticleManager.Instance != null)
        {
            int row = Mouse.Instance != null ? Mouse.Instance.GetRowFromY(origin.y) : 2;
            ParticleManager.Instance.SetParticle(ParticleType.Gloom, origin, row);
        }
        GameAPP.PlaySound((int)SoundType.Fume, 0.5f, 1.0f);
    }
}
