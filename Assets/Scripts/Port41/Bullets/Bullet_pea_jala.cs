using UnityEngine;

public class Bullet_pea_jala : Pea
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var z))
        {
            z.SetJalaed();
            DamageType type = theMovingWay == (int)BulletMoveWay.Split_left ? DamageType.Shieldless : DamageType.Normal;
            z.TakeSourcedDamage(type, Damage, fromType);
            ParticleManager.Instance?.SetParticle(ParticleType.LightRedSplat, transform.position, theBulletRow);
            PlaySound(z);
        }
        Die();
    }

    public override void HitLand()
    {
        ParticleManager.Instance?.SetParticle(ParticleType.LightRedSplat, transform.position, theBulletRow);
        EventManager.TriggerEvent(GameEvent.OnBulletHitLand, this);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
