using UnityEngine;

public class Bullet_superMelon : Bullet_melon
{
    public int p;

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var z))
        {
            z.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
            AttackOtherZombie(z);
            PlaySound(z);
            if (p == 0 && Board.Instance != null)
            {
                // Split into corn melon & melon fragments
                var fragment = Port41BulletHelper.SpawnLobbedBullet(transform.position.x, transform.position.y + 0.3f,
                    theBulletRow, zombie, 66, 140, 1.1f, 0.45f);
                if (fragment != null && fragment.TryGetComponent<Bullet>(out var child))
                {
                    child.fromType = fromType;
                    child.parentPlant = parentPlant;
                }
            }
            Die();
            return;
        }
        base.HitZombie(zombie);
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(55, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        CreateParticle.SetParticle(60, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        AttackOtherZombie(null);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }
}
