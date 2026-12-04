using UnityEngine;

public class Bullet_butter_iron : Bullet_butter
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
        {
            target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage + target.theFirstArmorHealth, fromType);
            target.Buttered(4f, true);
        }

        HitLand();
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(18, transform.position, theBulletRow);
        GameAPP.PlaySound(100, 0.5f, 1f);
        Die();
    }
}
