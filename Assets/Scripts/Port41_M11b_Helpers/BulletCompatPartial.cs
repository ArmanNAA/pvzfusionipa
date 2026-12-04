using UnityEngine;

public partial class Bullet : MonoBehaviour
{
    public BulletStatus bulletStatus = BulletStatus.Default;
    public bool TargetOnly { get; set; }
    public Vector2 targetPosition;
    public bool UmbrellaRedirected { get; set; }
    protected float flightTimer = 1f;
    protected float flightDuration = 1f;
    protected Vector2 startThrowPos;
    protected bool throwing;
    protected Zombie throwTargetZombie;
    protected Plant throwTargetPlant;
    private BulletMoveWay? configuredMoveWay;
    private bool continuingLob;
    private Vector2 lobAcceleration;
    private bool usesJumpArc;
    private float lastJumpStep = float.NegativeInfinity;

    internal BulletMoveWay HitMoveWay
    {
        get
        {
            var movement = (BulletMoveWay)theMovingWay;
            if (movement == configuredMoveWay) return movement;
            if (theMovingWay == -1 && TryGetComponent<Port41LobbedBulletMover>(out _))
                return BulletMoveWay.Throw;
            // The original iOS project used 3 for short shots and 6 for homing shots.
            if (movement == BulletMoveWay.Track && isShort)
                return BulletMoveWay.Puff;
            if (movement == BulletMoveWay.Free && !FreeAim && !TryGetComponent<Port41DirectionalBulletMover>(out _))
                return BulletMoveWay.MoveRight;
            if (movement == BulletMoveWay.Left && !isZombieBullet
                && (this is TrackBullet || this is Bullet_ultimateStar || FreeAim))
                return BulletMoveWay.Track;
            return movement;
        }
    }

    public virtual void InitData()
    {
        if (theBulletDamage <= 0) theBulletDamage = 20;
        trackSpeed = 5f;
        if (TryGetComponent<Rigidbody2D>(out var rb)) rb.velocity = Vector2.zero;
        gameObject.layer = LayerMask.NameToLayer("Default");
        hasHitTarget = false;
        isLand = false;
        bulletStatus = BulletStatus.Default;
        TargetOnly = false;
    }

    private bool eventScaleChanged;
    private Vector3 scaleBeforeEvent;
    private bool relayedToCabbageFume;

    public virtual void HitLand()
    {
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    public virtual void JumpLand()
    {
        if (Board.Instance != null && Board.Instance.GetBoxType(Lawnf.GetColumnFromX(transform.position.x), theBulletRow) == BoxType.Water)
            ParticleManager.Instance?.Spawn(ParticleType.WaterSplats, transform.position, theBulletRow);
    }

    public virtual void KeepHiting(Zombie zombie)
    {
        if (zombie != null)
            zombie.TakeSourcedDamage(HitDamageType, theBulletDamage, fromType);
    }

    public void LeftUpdate()
    {
        Vx = -StraightSpeed;
        Vy = 0f;
        currentDireciton = Vector2.left;
        transform.Translate(StraightSpeed * Time.fixedDeltaTime * Vector3.left);
        MoveDieUpdate(transform.position);
    }

    protected virtual bool Blocked(Plant plant)
    {
        if (plant == null) return false;
        foreach (var p in Lawnf.Get3x3Plants(plant.thePlantColumn, plant.thePlantRow))
        {
            if (p != null && TypeMgr.UmbrellaPlants((MixData.PlantType)p.thePlantType))
            {
                if (p.TryGetComponent<Animator>(out var a) && a.speed > 0f) return true;
            }
        }
        return false;
    }

    protected virtual void MoveDieUpdate(Vector2 currentPosition)
    {
        if (theExistTime > 12f || currentPosition.x > 13f || currentPosition.x < -13f || currentPosition.y > 9f || currentPosition.y < -9f)
            Die();
    }

    protected virtual void OnDeath() { }

    public virtual void OnFire(Plant torch)
    {
        if (torch != null && fireLevel <= 0) { fireLevel = 1; theBulletDamage = Mathf.RoundToInt(theBulletDamage * 1.5f); }
    }

    public void BeginEventLifetime() { theExistTime = 0f; hasHitTarget = false; }

    public void CannonBulletUpdate()
    {
        if (!throwing)
        {
            if (Mouse.Instance != null)
            {
                int col = Mouse.Instance.GetColumnFromX(transform.position.x);
                if (col < 0 || col > 11) { Die(); return; }
            }
            transform.Translate(Vector3.right * (Time.fixedDeltaTime * 7.5f));
            return;
        }
        JumpUpdate();
    }

    private void DelayDie() => Invoke(nameof(Die), 0.1f);

    private void FireOtherZombie(Zombie targetZombie, bool warm)
    {
        if (targetZombie == null || targetZombie.theStatus == 1) return;
        targetZombie.TakeDamage(1, Mathf.Max(20, theBulletDamage / 2));
        if (warm) targetZombie.Warm();
    }

    public void FreeUpdate()
    {
        transform.position += (Vector3)(currentDireciton.normalized * (6f * Time.fixedDeltaTime));
        MoveDieUpdate(transform.position);
    }

    private void HitLandUpdate()
    {
        if (TryGetComponent<Rigidbody2D>(out var rb) && rb.velocity.y < 0f && transform.position.y <= startPosition.y - 0.55f)
        {
            isLand = true;
            HitLand();
        }
        else if (transform.position.y <= startPosition.y - 0.55f)
        {
            isLand = true;
            HitLand();
        }
    }

    public void JumpUpdate()
    {
        if (throwing)
        {
            if (Time.inFixedTimeStep)
            {
                if (lastJumpStep == Time.fixedTime) return;
                lastJumpStep = Time.fixedTime;
            }
            flightTimer += Time.fixedDeltaTime;
            float t = flightDuration > 0.01f ? Mathf.Clamp01(flightTimer / flightDuration) : 1f;
            Vector2 linear = Vector2.Lerp(startThrowPos, targetPosition, t);
            transform.position = new Vector3(linear.x, linear.y + Mathf.Sin(t * Mathf.PI) * 2.2f, transform.position.z);
            if (shadow != null) shadow.transform.position = new Vector3(linear.x, linear.y, shadow.transform.position.z);
            if (t >= 1f) { throwing = false; OnThrowHit(); }
            return;
        }
        if (shadow != null && transform.position.y <= shadow.transform.position.y && Vy < 0f)
        {
            transform.position = shadow.transform.position;
            Vy = 4f;
            JumpLand();
        }
    }

    public void OnMoveWayChanged(BulletMoveWay moveWay)
    {
        configuredMoveWay = moveWay;
        theMovingWay = (int)moveWay;
        FreeAim = moveWay is BulletMoveWay.Free or BulletMoveWay.Track or BulletMoveWay.SmoothTrack;
    }

    public void OnThrowHit()
    {
        if (!relayedToCabbageFume && Board.Instance != null && !isZombieBullet)
        {
            int col = Mouse.Instance != null ? Mouse.Instance.GetColumnFromX(transform.position.x) : Lawnf.GetColumnFromX(transform.position.x);
            foreach (var p in Lawnf.GetPlants((int)MixData.PlantType.CabbageFume, Board.Instance))
            {
                if (p is CabbageFume fume && fume.thePlantRow == theBulletRow && fume.thePlantColumn < col
                    && fume.GetPlantStatus() == PlantStatus.Default && fume.isActiveAndEnabled && fume.IsPlantActive())
                {
                    relayedToCabbageFume = true;
                    CabbageFume.RelayLobImpact(this, Board.Instance);
                    break;
                }
            }
        }
        ResolveLobbedImpact(throwTargetZombie, throwTargetPlant);
    }

    internal void ResolveLobbedImpact(Zombie target, Plant plant = null)
    {
        if (destructionRequested || hasHitTarget) return;

        if (BulletHitFilter.CanHit(this, target, BulletMoveWay.Throw))
        {
            HitResolvedZombie(target);
            if (destructionRequested || hasHitTarget || continuingLob || throwing) return;
        }
        if (CheckPlant(plant, landing: true)) return;
        hasHitTarget = true;
        if (!isZombieBullet && plant != null && plant.thePlantHealth > 0)
            HitPlant(plant.gameObject);
        else
            HitLand();
    }

    private void Rebound(Plant plant)
    {
        ResetRebound();
        int damageToPlant = 0;
        switch (theBulletType)
        {
            case 3:
            case 194:
                Damage = 1000;
                damageToPlant = 200;
                break;
            case 23:
            case 101:
                damageToPlant = 50;
                break;
            case 126:
                damageToPlant = 600;
                break;
        }
        if (damageToPlant > 0)
        {
            plant.TakeDamage(damageToPlant);
            plant.FlashOnce();
        }
        if (plant is MelonUmbrella melon)
            melon.storgedDamage += Damage;
        if (plant is Umbrellaleaf umbrella)
        {
            if (umbrella.UmbrellaPot != null) Damage *= 2;
            if (!umbrella.blocking && plant.TryGetComponent<Animator>(out var animator))
            {
                animator.SetTrigger("block2");
                umbrella.blocking = true;
            }
        }
    }

    private void ReboundFromShield(Plant plant)
    {
        ResetRebound();
        int damageToPlant;
        if (theBulletType is 3 or 23 or 194)
        {
            Damage = 1000;
            damageToPlant = 500;
        }
        else
        {
            damageToPlant = Damage / 2;
        }
        plant.TakeDamage(damageToPlant);
        plant.FlashOnce();
    }

    private void ResetRebound()
    {
        isZombieBullet = false;
        OnMoveWayChanged(BulletMoveWay.MoveRight);
        hitTimes = 0;
        hasHitTarget = false;
        currentDireciton = Vector2.right;
        transform.rotation = Quaternion.identity;
        int layer = LayerMask.NameToLayer("Bullet");
        if (layer >= 0) gameObject.layer = layer;
        if (TryGetComponent<Port41DirectionalBulletMover>(out var directionMover))
            directionMover.enabled = false;
        if (TryGetComponent<Rigidbody2D>(out var body))
            body.velocity = Vector2.zero;
    }

    protected Vector2 GetLobVelocity()
    {
        if (continuingLob) return new Vector2(Vx, Vy);
        if (TryGetComponent<Port41LobbedBulletMover>(out var mover) && mover.enabled)
        {
            mover.GetArcKinematics(out Vector2 velocity, out lobAcceleration);
            return velocity;
        }
        if (usesJumpArc)
        {
            float phase = Mathf.Clamp01(flightTimer / flightDuration) * Mathf.PI;
            float frequency = Mathf.PI / flightDuration;
            lobAcceleration = Vector2.down * (2.2f * frequency * frequency);
            return (targetPosition - startThrowPos) / flightDuration
                + Vector2.up * (2.2f * frequency * Mathf.Cos(phase));
        }
        if (Vx != 0f || Vy != 0f) return new Vector2(Vx, Vy);
        return TryGetComponent<Rigidbody2D>(out var body) ? body.velocity : Vector2.zero;
    }

    protected void ContinueLob(Vector2 velocity)
    {
        continuingLob = true;
        throwing = false;
        Vx = velocity.x;
        Vy = velocity.y;
        if (lobAcceleration.y >= 0f) lobAcceleration = Vector2.down * 10f;
        OnMoveWayChanged(BulletMoveWay.Throw);
        if (TryGetComponent<Port41LobbedBulletMover>(out var mover)) mover.enabled = false;
        if (TryGetComponent<Collider2D>(out var collider)) collider.enabled = true;
        if (TryGetComponent<Rigidbody2D>(out var body)) body.velocity = Vector2.zero;
    }

    private bool AdvanceLob()
    {
        float dt = Time.fixedDeltaTime;
        Vector2 velocity = new Vector2(Vx, Vy);
        Vector3 position = transform.position + (Vector3)((velocity + lobAcceleration * (0.5f * dt)) * dt);
        velocity += lobAcceleration * dt;
        Vx = velocity.x;
        Vy = velocity.y;
        transform.position = position;
        float ground = Mouse.Instance != null ? Mouse.Instance.GetLandY(position.x, theBulletRow) : Lawnf.GetBoxYFromRow(theBulletRow);
        if (shadow != null) shadow.transform.position = new Vector3(position.x, ground, shadow.transform.position.z);
        if (Vy >= 0f || position.y >= ground + 0.5f) return false;

        continuingLob = false;
        hasHitTarget = true;
        HitLand();
        return true;
    }

    private void Rebound2(Plant plant)
    {
        if (plant != null) plant.FlashOnce();
        isZombieBullet = !isZombieBullet;
        theBulletDamage = Mathf.Max(20, theBulletDamage * 2);
        OnMoveWayChanged(BulletMoveWay.Free);
        gameObject.layer = LayerMask.NameToLayer("Default");
        currentDireciton = -currentDireciton;
        transform.Rotate(0f, 0f, 180f);
    }

    public void RightFreeUpdate()
    {
        transform.Translate(6f * Time.fixedDeltaTime * Vector3.right);
        MoveDieUpdate(transform.position);
    }

    public void SetEventScale(float multiplier)
    {
        if (!eventScaleChanged)
        {
            scaleBeforeEvent = transform.localScale;
            eventScaleChanged = true;
        }
        transform.localScale = scaleBeforeEvent * multiplier;
    }

    public void SmoothTrackUpdate()
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target) || !CanTrackZombie(target))
            zombie = GetNearestZombie();
        if (zombie != null)
        {
            Vector2 delta = (Vector2)zombie.transform.position - (Vector2)transform.position;
            float targetAngle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            float smoothAngle = Mathf.LerpAngle(transform.eulerAngles.z, targetAngle, Time.fixedDeltaTime * 8f);
            if (TryGetComponent<Rigidbody2D>(out var rb)) rb.rotation = smoothAngle;
            transform.rotation = Quaternion.Euler(0f, 0f, smoothAngle);
        }
        TrackUpdate();
    }

    public void ThrowTo(Vector2 targetPos, Vector2? pos = null, float? duration = null)
    {
        startThrowPos = pos ?? (Vector2)transform.position;
        targetPosition = targetPos;
        flightDuration = Mathf.Max(0.25f, duration ?? 1.1f);
        flightTimer = 0f;
        usesJumpArc = true;
        throwing = true;
        theMovingWay = (int)BulletMoveWay.Throw;
    }

    public void ThrowTo(Plant plant, Vector2? pos = null, float? duration = null)
    {
        throwTargetPlant = plant;
        throwTargetZombie = null;
        ThrowTo(plant != null ? (Vector2)plant.transform.position : (Vector2)transform.position + Vector2.left * 3f, pos, duration);
    }

    public void ThrowTo(Zombie target, Vector2? pos = null, float? duration = null)
    {
        throwTargetZombie = target;
        throwTargetPlant = null;
        ThrowTo(target != null ? (Vector2)target.transform.position : (Vector2)transform.position + Vector2.right * 4f, pos, duration);
    }

    public void ThrowToNull(Vector2? pos = null, float? duration = null)
    {
        throwTargetZombie = null;
        throwTargetPlant = null;
        Vector2 origin = pos ?? (Vector2)transform.position;
        ThrowTo(origin + new Vector2(4.5f, 0f), origin, duration);
    }
}
