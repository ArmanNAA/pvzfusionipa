using UnityEngine;

public class Bullet_superStar : Bullet_star
{
    protected override void Awake()
    {
        base.Awake();
        track = true;
    }

    protected override bool RequireSameLane => IsLanternShot && track && LanternShotStatus != BulletStatus.Lanternstar_advanced;

    protected override bool AllowHitAir()
    {
        return !IsLanternShot || track;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z)) { HitLand(); return; }
        z.TakeSourcedDamage(IsLanternShot ? HitDamageType : DamageType.Normal, theBulletDamage, fromType);
        CreateParticle.SetParticle(44, transform.position, z.theZombieRow);
        PlaySound(z);
        Die();
    }

    public override void HitLand()
    {
        if (this == null) return;
        if (theBulletDamage < 0) theBulletDamage = 20;
        if (theBulletRow < 0) theBulletRow = 0;
        if (!IsLanternShot && Board.Instance != null && theExistTime > 0f && theBulletDamage > 0 && zombieLayer != 0)
        {
            var _hitCols = Physics2D.OverlapCircleAll(transform.position, 0.85f, zombieLayer);
            for (int _hi = 0; _hi < _hitCols.Length; _hi++)
            {
                if (_hitCols[_hi] != null && _hitCols[_hi].TryGetComponent<Zombie>(out var _hz) && _hz.theStatus != 1 && !_hz.isMindControlled)
                { _hz.TakeDamage(0, Mathf.Max(5, theBulletDamage / 4)); break; }
            }
        }
        CreateParticle.SetParticle(44, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        base.Update();
        if (IsLanternShot)
        {
            if (!movingToCircle && !track && theExistTime > 0.3f)
            {
                track = true;
                currentDireciton = Vector2.left;
            }
            return;
        }
        if (track) TrackUpdate();
    }

    protected override bool CanTrackZombie(Zombie target)
    {
        return base.CanTrackZombie(target)
            && (!IsLanternShot || LanternShotStatus == BulletStatus.Lanternstar_advanced
                || target.theZombieRow == theBulletRow);
    }

    protected override GameObject GetNearestZombie()
    {
        if (!IsLanternShot) return base.GetNearestZombie();
        GameObject airborne = FindClosestTrackedZombie(target =>
            TypeMgr.IsAirborneZombie(target) && BulletHitFilter.CanHitZombie(this, target, sameLane: false, allowAirborne: true));
        if (airborne != null) return airborne;
        return FindClosestTrackedZombie(target => BulletHitFilter.CanHitZombie(this, target, sameLane: false, allowAirborne: true));
    }

    protected virtual void TrackUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        base.TrackUpdate();
        if (zombie == null) zombie = FindStarTarget();
        if (zombie != null && TryGetComponent<Rigidbody2D>(out var rb))
        {
            Vector2 dir = ((Vector2)zombie.transform.position - (Vector2)transform.position).normalized;
            rb.velocity = Vector2.Lerp(rb.velocity, dir * 8f, Time.deltaTime * 5f);
        }
    }
}
