using UnityEngine;

public class Bullet_star : Bullet
{
    private StarBlover capturedByBlover;
    private float trackingSpeedMultiplier = 1f;
    internal bool WasCaptured { get; private set; }
    protected bool backwardShot;
    public float accelerateTime;
    public float angularSpeed = 120f;
    public float angle;
    public bool movingToCircle;
    public bool track;
    private Transform star;
    private bool scaredyShot;
    protected bool IsLanternShot { get; private set; }
    protected BulletStatus LanternShotStatus { get; private set; }

    internal void BeginLanternShot(Vector2 direction, bool backward, BulletStatus status)
    {
        IsLanternShot = true;
        LanternShotStatus = status;
        currentDireciton = direction;
        backwardShot = backward;
        movingToCircle = false;
        track = false;
    }

    internal void BeginScaredyShot(Vector2 direction)
    {
        scaredyShot = true;
        FreeAim = true;
        currentDireciton = direction;
    }

    protected override DamageType HitDamageType => backwardShot ? DamageType.Shieldless : DamageType.Normal;

    protected override void Awake()
    {
        base.Awake();
        star = transform.Find("ProjectileStar");
    }

    public void InheritBackwardShot(bool value)
    {
        backwardShot = value;
    }

    internal void InheritBackwardShot(Bullet_star source) => backwardShot = source.backwardShot;

    public void CaptureBeforeBlover(StarBlover blover)
    {
        capturedByBlover = blover;
        WasCaptured = true;
        accelerateTime = 0f;
        angularSpeed = 0f;
        if (TryGetComponent(out Collider2D hitbox)) hitbox.enabled = false;
        movingToCircle = true;
        theMovingWay = -1;
        var dirMover = GetComponent<Port41DirectionalBulletMover>();
        if (dirMover != null) Destroy(dirMover);
    }

    public bool IsCapturedBy(StarBlover blover)
    {
        return capturedByBlover == blover;
    }

    public void ReleaseFromBlover(bool boost = false, float speedMultiplier = 1.5f)
    {
        capturedByBlover = null;
        if (boost) trackingSpeedMultiplier *= speedMultiplier;
        movingToCircle = false;
        track = true;
        IsLanternShot = false;
        theMovingWay = -1;
        hasHitTarget = false;
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = true;
    }

    protected override void Update()
    {
        if (GameAPP.theGameStatus != 0 || IsDestructionRequested)
        {
            return;
        }
        if (star != null)
        {
            star.Rotate(0f, 0f, 360f * Time.deltaTime);
        }
        if (movingToCircle)
        {
            return;
        }
        if (IsLanternShot)
        {
            base.Update();
            if (track)
                TrackUpdate();
            else
                transform.position += (Vector3)(currentDireciton * (7f * Time.deltaTime));
            MoveDieUpdate(transform.position);
            return;
        }
        if (track)
        {
            StarTrackUpdate();
            return;
        }
        if (scaredyShot && theMovingWay == (int)BulletMoveWay.Free)
        {
            theExistTime += Time.deltaTime;
            transform.position += (Vector3)(currentDireciton * (StraightSpeed * Time.deltaTime));
            MoveDieUpdate(transform.position);
            return;
        }
        base.Update();
    }

    protected virtual void StarTrackUpdate()
    {
        theExistTime += Time.deltaTime;
        if (theExistTime > 10f)
        {
            Die();
            return;
        }
        if (zombie == null || (zombie.TryGetComponent<Zombie>(out var cur) && cur.theStatus == 1))
        {
            zombie = FindStarTarget();
        }
        if (zombie != null && zombie.TryGetComponent<Collider2D>(out var col))
        {
            Vector3 dst = col.bounds.center;
            transform.position = Vector2.MoveTowards(transform.position, dst, 7f * trackingSpeedMultiplier * Time.deltaTime);
        }
        else
        {
            transform.position += 6f * trackingSpeedMultiplier * Time.deltaTime * Vector3.right;
        }
    }

    protected virtual GameObject FindStarTarget()
    {
        if (Board.Instance == null) return null;
        GameObject best = null;
        float bestDist = float.MaxValue;
        foreach (GameObject item in Board.Instance.zombieArray)
        {
            if (item == null || !item.TryGetComponent<Zombie>(out var z)) continue;
            if (z.isMindControlled || z.theStatus == 1 || z.theStatus == 3 || z.theStatus == 9) continue;
            if (z.shadow != null && z.shadow.transform.position.x > 9.5f) continue;
            float d = Vector2.Distance(transform.position, item.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = item;
            }
        }
        return best;
    }

    protected virtual bool RequireSameLane => false;

    protected override void CheckZombie(GameObject zombie)
    {
        if (hasHitTarget || movingToCircle || zombie == null || !zombie.TryGetComponent<Zombie>(out var target)
            || !BulletHitFilter.CanHitZombie(this, target, sameLane: RequireSameLane, allowAirborne: AllowHitAir()))
            return;
        if (TargetOnly && target.gameObject != this.zombie)
            return;
        if (track && this.zombie != null && this.zombie.TryGetComponent<Zombie>(out var locked)
            && locked.theHealth > 0f && !locked.beforeDying && target.gameObject != this.zombie)
            return;
        hasHitTarget = true;
        HitZombie(zombie);
    }

    protected virtual bool AllowHitAir()
    {
        return track;
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(44, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z))
        {
            Die();
            return;
        }
        if (isHot)
        {
            FireZombie(zombie);
            return;
        }
        z.TakeSourcedDamage(HitDamageType, theBulletDamage, fromType);
        CreateParticle.SetParticle(44, transform.position, z.theZombieRow);
        PlaySound(z);
        Die();
    }

    public override void InitData()
    {
        base.InitData();
        hasHitTarget = false;
        theExistTime = 0f;
        transform.localScale = Vector3.one;
    }

    protected override void HitPlant(GameObject plant)
    {
        if (plant != null && plant.TryGetComponent<Plant>(out var p))
        {
            p.TakeDamage(theBulletDamage);
            p.FlashOnce();
        }
        CreateParticle.SetParticle(44, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void MoveDieUpdate(Vector2 currentPosition)
    {
        base.MoveDieUpdate(currentPosition);
        if (Mathf.Abs(currentPosition.x) > 12f || Mathf.Abs(currentPosition.y) > 8f)
            Die();
    }
}
