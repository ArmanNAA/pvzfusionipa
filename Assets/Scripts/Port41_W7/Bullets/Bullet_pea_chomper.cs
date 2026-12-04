using UnityEngine;

public class Bullet_pea_chomper : Bullet
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            Die();
            return;
        }

        int row = target.board != null ? target.board.VisualRow(target.theZombieRow) : target.theZombieRow;
        ParticleManager.Instance?.SetParticle(ParticleType.BigChomp, transform.position, row);
        GameAPP.PlaySound(49, 0.5f, 1f);

        if (!TypeMgr.IsBossZombie(target.theZombieType) && Random.Range(0, 8) == 0)
            target.Die(2);
        else
            target.TakeSourcedDamage(DamageType.NormalAll, theBulletDamage, fromType);

        Die();
    }
}
