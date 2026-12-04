using System.Collections.Generic;
using UnityEngine;

public class Weapon_fume : PlayerWeapon
{
    public float height = 1.5f;
    public ParticleSystem particle;
    public ParticleSystem fireParticle;
    private float fumeTickTimer;

    private void FixedUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        fumeTickTimer += Time.fixedDeltaTime;
        if (fumeTickTimer >= 0.25f) { fumeTickTimer = 0f; AttackZombies(); }
    }

    private void AttackZombies()
    {
        Vector2 origin = player != null && player.center != null ? (Vector2)player.center.position : (Vector2)transform.position;
        Vector2 center = origin + new Vector2(3.2f, 0f);
        Vector2 size = new Vector2(6.4f, Mathf.Max(1.0f, height));
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f);
        HashSet<int> struck = new HashSet<int>();
        int dmg = Mathf.Max(AttackDamage, 30);
        foreach (var c in hits)
        {
            if (c == null || !c.TryGetComponent<Zombie>(out var z) || z.theStatus == 1 || z.isMindControlled) continue;
            if (struck.Add(z.GetInstanceID())) z.TakeDamage(0, dmg);
        }
    }

    protected override void Shoot()
    {
        if (particle != null) particle.Play();
        if (fireParticle != null) fireParticle.Play();
        GameAPP.PlaySound((int)SoundType.Fume, 0.5f, 1.0f);
        AttackZombies();
    }
}
