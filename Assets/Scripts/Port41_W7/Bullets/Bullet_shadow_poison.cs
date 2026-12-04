using UnityEngine;

public class Bullet_shadow_poison : Bullet_pierce
{
    public BlackHole holePrefab;

    private float attackRadius;
    private bool freeAfterTracking;

    public override void InitData()
    {
        base.InitData();
        attackRadius = Lawnf.TravelUltimate(48) ? 0.8f : 0.5f;
        maxDistinctHits = int.MaxValue;
    }

    protected override void Start()
    {
        base.Start();
        // Port41BulletHelper also instantiates these prefabs directly.
        if (attackRadius <= 0f)
        {
            attackRadius = Lawnf.TravelUltimate(48) ? 0.8f : 0.5f;
            maxDistinctHits = int.MaxValue;
        }
    }

    protected override void Update()
    {
        if (GameAPP.theGameStatus != 0 || IsDestructionRequested) return;

        Vector2 previousPosition = transform.position;
        base.Update();
        if (theMovingWay == (int)BulletMoveWay.SmoothTrack)
            SmoothTrackUpdate();
        else if (freeAfterTracking)
            FreeUpdate();

        if (transform.childCount == 0) return;
        Vector2 movement = (Vector2)transform.position - previousPosition;
        if (movement.sqrMagnitude == 0f && TryGetComponent<Rigidbody2D>(out var rb))
            movement = rb.velocity;
        if (movement.sqrMagnitude > 0f)
            transform.GetChild(0).rotation = Lawnf.GetRotateFromSpeed(movement);
    }

    protected override void HitZombie(GameObject target)
    {
        if (theMovingWay != (int)BulletMoveWay.SmoothTrack) return;

        freeAfterTracking = true;
        // Live base movement uses 5 for its three-way down shot.
        theMovingWay = -1;
        FreeAim = true;
        zombie = null;
    }

    public void AttackZombies()
    {
        if (GameAPP.theGameStatus != 0 || IsDestructionRequested) return;

        bool hit = false;
        foreach (Collider2D contact in Physics2D.OverlapCircleAll(transform.position, attackRadius, zombieLayer))
        {
            if (contact == null || !contact.TryGetComponent<Zombie>(out var target)
                || target.isMindControlled || !Lawnf.InLandStatus(target.theStatus))
                continue;

            target.TakeSourcedDamage(DamageType.Shieldless, Damage, fromType);
            target.AddPoisonLevel();
            hit = true;
        }
        if (hit)
            GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        AttackZombies();
    }
}
