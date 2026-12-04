using UnityEngine;

public class Bullet_pea_threeCherry : Bullet
{
    public GameObject bombPrefab;

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        TimeBomb existing = target.GetComponentInChildren<TimeBomb>();
        if (existing != null)
        {
            existing.Charge(theBulletDamage);
            target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        }
        else
        {
            SetBomb(target);
        }

        CreateParticle.SetParticle(10, transform.position, theBulletRow);
        PlaySound(target);
        Die();
    }

    protected void SetBomb(Zombie target)
    {
        if (bombPrefab == null || target == null || Board.Instance == null) return;

        Vector3 position = target.TryGetComponent<Collider2D>(out var hitbox)
            ? hitbox.bounds.center
            : target.transform.position;
        GameObject bomb = Instantiate(bombPrefab, position, Quaternion.identity, target.transform);
        if (bomb.TryGetComponent<TimeBomb>(out var timer))
        {
            timer.zombie = target;
            timer.damage = theBulletDamage;
            timer.fromType = (int)fromType;
        }
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        CreateParticle.SetParticle(10, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
