using UnityEngine;

public class Bullet_helmetPea_black_big : Bullet_pierce
{
    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = 10;
    }

    protected override void OnDeath()
    {
        if (hitTimes < maxDistinctHits || CreateBullet.Instance == null) return;

        Vector3 origin = transform.position;
        int damage = theBulletDamage / 5;
        for (int speedStep = 0; speedStep < 5; speedStep++)
        {
            for (int angle = -90; angle <= 90; angle += 10)
            {
                float radians = angle * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
                GameObject shot = Port41BulletHelper.SpawnDirectionalBullet(origin.x, origin.y,
                    theBulletRow, direction, 204, damage, 6f + 0.5f * speedStep, rotateRoot: true);
                if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) continue;

                bullet.Damage = damage;
                bullet.fromType = fromType;
                bullet.FreeAim = true;
            }
        }

        GameAPP.PlaySound(40, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(121, origin, theBulletRow);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        ParticleManager.Instance?.SetParticle(18, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        target.KnockBack(0.5f, 1);
        target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        ParticleManager.Instance?.SetParticle(18, transform.position, theBulletRow);
        PlaySound(target);

        Board owner = GetComponentInParent<Board>();
        if (owner != null && owner.columnNum > 0 && Lawnf.GetColumnFromX(transform.position.x) >= owner.columnNum - 1)
        {
            hitTimes = maxDistinctHits;
            Die();
        }
    }
}
