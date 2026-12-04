using UnityEngine;

public class Bullet_lotusSpruce : Bullet
{
    public void AttackZombies()
    {
        Vector2 position = transform.position;
        foreach (Collider2D contact in Physics2D.OverlapCircleAll(position, 2f, zombieLayer))
        {
            if (contact == null || !contact.TryGetComponent<Zombie>(out var target)
                || target.isMindControlled || target.IsAwaitingVisibleEntrance
                || Mathf.Abs(target.theZombieRow - theBulletRow) > 1
                || !IsLandAoeStatus((ZombieStatus)target.theStatus))
            {
                continue;
            }

            target.SetCold(15f);
            target.SetFreeze(4f);
            target.TakeSourcedDamage(DamageType.NormalAll, theBulletDamage, fromType);
        }

        ParticleManager.Instance?.SetParticle(85, position, theBulletRow);
    }

    public override void HitLand()
    {
        AttackZombies();
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
            PlaySound(target);
        HitLand();
    }

    private static bool IsLandAoeStatus(ZombieStatus status)
    {
        return status != ZombieStatus.Dying
            && status != ZombieStatus.Snokle_inWater
            && status != ZombieStatus.Flying
            && status != ZombieStatus.Miner_digging
            && status != ZombieStatus.Imp_fly
            && status != ZombieStatus.Polo_bigJump
            && status != ZombieStatus.Boss
            && status != ZombieStatus.Bungi_wating
            && status != ZombieStatus.Bungi_down
            && status != ZombieStatus.Bungi_up
            && status != ZombieStatus.Bungi_awake;
    }
}
