using UnityEngine;

public class Bullet_ultimateStar_solar_fire : Bullet_ultimateStar_solar
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target) && target is IAirCrashable crashable)
            crashable.OnAirCrash();

        FireZombie(zombie);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        ParticleManager.Instance?.SetParticle(ParticleType.Fire, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
        Die();
    }
}
