using UnityEngine;

public class Bullet_sword : Bullet_pierce
{
    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = int.MaxValue;
    }

    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target))
            return;

        target.TakeSourcedDamage(DamageType.Shieldless, Damage, fromType);
        PlaySound(target);
    }

    public override void HitLand()
    {
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
