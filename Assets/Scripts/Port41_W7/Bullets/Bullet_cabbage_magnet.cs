using UnityEngine;

public class Bullet_cabbage_magnet : Bullet_cabbage
{
    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.Shieldless, Damage, fromType);
        ParticleManager.Instance?.SetParticle(46, transform.position, target.theZombieRow);
        PlaySound(target);
        CabbageFume.RelayLobImpact(this, target.board);
        Die();
    }

    public override void HitLand()
    {
        ParticleManager.Instance?.SetParticle(46, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
