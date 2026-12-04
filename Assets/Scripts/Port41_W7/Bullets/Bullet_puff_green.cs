using Cysharp.Threading.Tasks;
using UnityEngine;

public class Bullet_puff_green : Bullet
{
    private int gloomHitLimit;
    private int gloomHitCount;
    private bool smoothTracking;
    private float angularVelocity;

    internal void ConfigureGloomShot(int maxHits, bool track)
    {
        gloomHitLimit = maxHits;
        if (track) BeginSmoothTracking().Forget();
    }

    private async UniTask BeginSmoothTracking()
    {
        var token = this.GetCancellationTokenOnDestroy();
        if (await UniTask.Delay(500, delayTiming: PlayerLoopTiming.FixedUpdate,
                cancellationToken: token).SuppressCancellationThrow())
            return;
        if (this == null || IsDestructionRequested || theMovingWay != -1) return;

        var mover = GetComponent<Port41DirectionalBulletMover>();
        if (mover != null)
        {
            mover.enabled = false;
            Destroy(mover);
        }
        var hitbox = GetComponent<Collider2D>();
        if (hitbox != null) hitbox.enabled = false;
        theMovingWay = (int)BulletMoveWay.SmoothTrack;
        trackSpeed = 10f;
        smoothTracking = true;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!smoothTracking || IsDestructionRequested || GameAPP.theGameStatus != 0) return;

        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target) || !CanAcquireTrackZombie(target))
        {
            zombie = GetNearestZombie();
            target = zombie != null ? zombie.GetComponent<Zombie>() : null;
        }

        Vector2 position = transform.position;
        Vector2 center = default;
        bool hasTarget = target != null && BulletHitFilter.TryGetAimPoint(target, out center);
        if (hasTarget)
        {
            Vector2 offset = center - position;
            float heading = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
            float angle = Mathf.SmoothDampAngle(transform.eulerAngles.z, heading, ref angularVelocity,
                0.15f, Mathf.Infinity, Time.fixedDeltaTime);
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        transform.position += transform.right * (trackSpeed * Time.fixedDeltaTime);
        if (shadow != null)
        {
            shadow.transform.position = transform.position - Vector3.up * 0.55f;
            shadow.transform.rotation = Quaternion.identity;
        }

        if (hasTarget && (center - position).sqrMagnitude < 1f
            && BulletHitFilter.CanHit(this, target))
        {
            HitZombie(target.gameObject);
            if (trackSpeed > 3f) trackSpeed -= 3f * Time.fixedDeltaTime;
        }
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z)) { base.HitZombie(zombie); return; }
        z.TakeSourcedDamage(DamageType.Normal, Damage, fromType);
        ParticleManager.Instance?.SetParticle(168, transform.position, z.theZombieRow);
        PlaySound(z);
        if (gloomHitLimit == 0)
        {
            Die();
            return;
        }

        hasHitTarget = false;
        if (++gloomHitCount >= gloomHitLimit) Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        ParticleManager.Instance?.SetParticle(168, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
