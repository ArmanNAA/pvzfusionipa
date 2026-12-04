using UnityEngine;

/// <summary>Homing flight with reacquisition, allegiance and an optional airborne targeting policy.</summary>
public class Bullet_magicTrack : TrackBullet
{
    public bool allowAirborne;
    [Min(0.05f)] public float maxLifetime = 8f;

    protected override void Start()
    {
        theMovingWay = 6;
        base.Start();
    }

    protected override bool CanTrackZombie(Zombie target) =>
        BulletHitFilter.CanHitZombie(this, target, sameLane: false, allowAirborne: allowAirborne);

    protected override bool CanAcquireTrackZombie(Zombie target) => CanTrackZombie(target);

    protected override void Update()
    {
        if (theExistTime >= Mathf.Max(0.05f, maxLifetime))
        {
            Die();
            return;
        }
        if (GameAPP.theGameStatus == 0 && !hasHitTarget)
        {
            theExistTime += Time.deltaTime;
            TrackUpdate();
        }
    }

    public override void HitLand()
    {
        if (ParticleManager.Instance != null)
            ParticleManager.Instance.SetParticle(ParticleType.SnowPeaSplat, transform.position, theBulletRow);
        EventManager.TriggerEvent(GameEvent.OnBulletHitLand, this);
        GameAPP.PlaySound(68);
        hasHitTarget = true;
        Die();
    }

    protected virtual void HitZombie(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1) return;
        zombie.TakeDamage(0, Mathf.Max(20, theBulletDamage));
        GameAPP.PlaySound(68);
        Die();
    }
}
