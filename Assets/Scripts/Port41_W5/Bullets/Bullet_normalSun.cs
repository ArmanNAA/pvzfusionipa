using UnityEngine;

public class Bullet_normalSun : Bullet
{
    [SerializeField] private int rogueStatus;

    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.Normal, Damage, fromType);
        PlaySound(target);
        if (rogueStatus == 3)
            CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.SmallSun, 0, transform.position);
        CreateParticle.SetParticle(96, transform.position, theBulletRow);
        Die();
    }
}
