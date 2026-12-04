using UnityEngine;

/// <summary>A ricochet variant with an extra wall reflection.</summary>
public class Bullet_zombieBlock2 : Bullet_zombieBlock
{
    protected override int ReflectionBudget => 2;

    protected override void HitZombie(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1) return;
        zombie.TakeDamage(0, Mathf.Max(40, theBulletDamage * 2));
        if (Board.Instance != null)
            CreateParticle.SetParticle(7, transform.position, zombie.theZombieRow);
        PlaySound(zombie);
    }
}
