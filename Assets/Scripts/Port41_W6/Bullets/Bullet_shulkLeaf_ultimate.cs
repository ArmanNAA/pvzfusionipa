using UnityEngine;

public class Bullet_shulkLeaf_ultimate : Bullet_pierce
{
    private const float ContactRadiusSquared = 1f;
    private int shootingLevel;
    private float angularVelocity;
    private Transform leafVisual;

    internal void SetLaunchLevel(int level) => shootingLevel = level;

    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = int.MaxValue;
        requireSameLane = false;
        if (transform.childCount > 0) leafVisual = transform.GetChild(0);
    }

    protected override void Start()
    {
        base.Start();
        if (theMovingWay == (int)BulletMoveWay.SmoothTrack && TryGetComponent<Collider2D>(out var collider))
            collider.enabled = false;
    }

    protected override bool CanTrackZombie(Zombie target)
    {
        return base.CanTrackZombie(target)
            && BulletHitFilter.CanHitZombie(this, target, sameLane: false)
            && Lawnf.InPcLandStatus(target.theStatus);
    }

    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target)) return;

        int ageBonus = (int)(shootingLevel * Damage * theExistTime * -0.1f);
        target.TakeSourcedDamage(DamageType.Shieldless, Damage - ageBonus, fromType);
        target.SetCold(15f);
        target.AddfreezeLevel(1);
        PlaySound(target);
        if (parentPlant != null && parentPlant.TryGetComponent<UltimateSpruce>(out var spruce))
            spruce.StealHealth();
    }

    protected override void Update()
    {
        if (IsDestructionRequested) return;
        base.Update();
        float lifetime = Mathf.Min(20f, shootingLevel + (Lawnf.TravelUltimate(32) ? 15f : 5f));
        if (theExistTime > lifetime) Die();
    }

    protected override void FixedUpdate()
    {
        if (IsDestructionRequested || GameAPP.theGameStatus != 0) return;
        if (theMovingWay != (int)BulletMoveWay.SmoothTrack)
        {
            base.FixedUpdate();
            return;
        }

        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target) || !CanTrackZombie(target))
            zombie = GetNearestZombie();

        float step = Time.fixedDeltaTime;
        float heading = transform.eulerAngles.z;
        if (zombie != null && zombie.TryGetComponent<Zombie>(out target)
            && BulletHitFilter.TryGetAimPoint(target, out var aim))
        {
            Vector2 delta = aim - (Vector2)transform.position;
            float targetHeading = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            heading = Mathf.SmoothDampAngle(heading, targetHeading, ref angularVelocity, 0.15f, Mathf.Infinity, step);

            if (delta.sqrMagnitude < ContactRadiusSquared && BulletHitFilter.CanHit(this, target))
            {
                HitZombie(zombie);
                hitTimes++;
                if (trackSpeed > 3f) trackSpeed -= 3f * step;
            }
        }
        else
        {
            base.FixedUpdate();
        }

        if (IsDestructionRequested) return;
        float radians = heading * Mathf.Deg2Rad;
        Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        transform.rotation = Quaternion.Euler(0f, 0f, heading);
        transform.position += (Vector3)(direction * (trackSpeed * step));

        if (leafVisual != null) leafVisual.Rotate(0f, 0f, (direction.x > 0f ? -600f : 600f) * step);
        if (shadow != null)
        {
            shadow.transform.position = transform.position - Vector3.up * 0.5f;
            shadow.transform.rotation = Quaternion.identity;
        }
    }

    protected override void MoveDieUpdate(Vector2 currentPosition)
    {
        if (zombie == null) base.MoveDieUpdate(currentPosition);
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (theMovingWay != (int)BulletMoveWay.SmoothTrack)
            base.OnTriggerEnter2D(collision);
    }
}
