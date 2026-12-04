using UnityEngine;

public class Bullet_hypnoPea_fire : Pea
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            Die();
            return;
        }

        float healthBefore = target.theHealth;
        bool dyingBefore = target.beforeDying;
        FireZombie(zombie);
        Bullet_hypnoPea.SummonOnDeath(target, healthBefore, dyingBefore);
    }
}
