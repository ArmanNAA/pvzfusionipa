using UnityEngine;

public class Weapon_squash : PlayerWeapon
{
    protected override void Shoot()
    {
        Vector2 origin = player != null && player.center != null ? (Vector2)player.center.position : (Vector2)transform.position;
        int dmg = Mathf.Max(AttackDamage * 5, 450);
        foreach (var c in Physics2D.OverlapCircleAll(origin + Vector2.right * 2.5f, 1.6f))
            if (c != null && c.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !z.isMindControlled) z.TakeDamage(11, dmg);
        GameAPP.PlaySound((int)SoundType.SquashHmm, 0.5f, 1.0f);
    }
}
