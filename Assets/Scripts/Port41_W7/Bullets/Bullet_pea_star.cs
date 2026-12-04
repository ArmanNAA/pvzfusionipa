using UnityEngine;

public class Bullet_pea_star : Bullet
{
    private float timeToBurst = 0.2f;
    private int burstsRemaining = 5;

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (IsDestructionRequested || GameAPP.theGameStatus != 0 || burstsRemaining == 0
            || CreateBullet.Instance == null || GameAPP.bulletPrefab[39] == null)
            return;

        timeToBurst -= Time.fixedDeltaTime;
        if (timeToBurst > 0f) return;

        timeToBurst = 0.5f;
        burstsRemaining--;
        Vector3 position = transform.position;
        for (int i = 0; i < 5; i++)
        {
            float angle = (-36f + 72f * i) * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var shot = Port41BulletHelper.SpawnDirectionalBullet(position.x, position.y, theBulletRow,
                direction, 39, theBulletDamage, rotateRoot: true);
            if (shot != null && shot.TryGetComponent<Bullet>(out var star))
            {
                star.theBulletDamage = theBulletDamage;
                star.fromType = fromType;
                star.parentPlant = parentPlant;
                star.isZombieBullet = isZombieBullet;
                star.FreeAim = true;
            }
        }
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        CreateParticle.SetParticle(44, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var z))
        {
            z.TakeDamage(0, Mathf.Max(20, theBulletDamage));
            PlaySound(z);
        }
        CreateParticle.SetParticle(44, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        Die();
    }
}
