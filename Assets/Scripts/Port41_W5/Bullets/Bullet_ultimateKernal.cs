using UnityEngine;

public class Bullet_ultimateKernal : Bullet
{
    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target)) return;

        target.TakeSourcedDamage(DamageType.Ice, Damage, fromType);
        target.AddfreezeLevel(10);
        PlaySound(target);
        Die();
    }
}
