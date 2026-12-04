using UnityEngine;

public class Bullet_fireStar : Bullet_star
{
    protected override void Awake()
    {
        base.Awake();
        isHot = true;
    }

    protected override bool AllowHitAir()
    {
        return true;
    }

    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        theBulletRow = target.theZombieRow;
        FireZombie(contact);
    }

    public override void HitLand()
    {
        GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(33, transform.position, theBulletRow);
        Die();
    }
}
