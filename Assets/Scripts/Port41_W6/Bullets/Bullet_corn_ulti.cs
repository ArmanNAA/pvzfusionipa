using UnityEngine;

public class Bullet_corn_ulti : Bullet_kernal
{
    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target)) return;

        GameAPP.PlaySound(Random.Range(98, 100), 0.5f, 1f);
        target.TakeSourcedDamage(DamageType.Shieldless, Damage + 5 * target.PoisonLevel, fromType);
        target.AddPoisonLevel();
        Die();
    }
}
