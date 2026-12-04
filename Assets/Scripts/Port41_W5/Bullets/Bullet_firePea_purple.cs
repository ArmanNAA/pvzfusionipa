using UnityEngine;

public class Bullet_firePea_purple : Bullet_firePea
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            base.HitZombie(zombie);
            return;
        }

        GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(33, transform.position, target.theZombieRow);

        if (target.board != null && target.board.boardTag.playerShooting)
        {
            AoeDamage.SmallBombPotato(transform.position, 1f, zombieLayer, target.theZombieRow, theBulletDamage * 2, (int)fromType);
        }
        else
        {
            target.TakeSourcedDamage(DamageType.NormalAll, theBulletDamage * 2 / 3, fromType);
            AoeDamage.SmallBombPotato(transform.position, 1f, zombieLayer, target.theZombieRow, theBulletDamage / 3,
                (int)fromType, affected => affected.SetEmbered());
        }

        Die();
    }
}
