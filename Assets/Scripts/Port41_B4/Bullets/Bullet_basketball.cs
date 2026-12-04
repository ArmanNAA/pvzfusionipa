using UnityEngine;

public class Bullet_basketball : Bullet_cabbage
{
    protected override void HitZombie(GameObject contact)
    {
        if (contact != null && contact.TryGetComponent<Zombie>(out var target))
            target.TakeSourcedDamage(DamageType.Normal, Damage, fromType);
        Die();
    }

    public override void HitLand()
    {
        Die();
    }

    protected override void HitPlant(GameObject contact)
    {
        if (contact != null && contact.TryGetComponent<Plant>(out var target))
        {
            target.TakeDamage(Damage);
            target.FlashOnce();
        }
        Die();
    }
}
