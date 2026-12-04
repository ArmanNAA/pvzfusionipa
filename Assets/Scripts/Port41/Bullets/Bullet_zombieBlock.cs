using UnityEngine;

/// <summary>A bounded ricochet trajectory with configurable impact feedback.</summary>
public class Bullet_zombieBlock : Bullet_pierce
{
    [Min(0f)] public float speed = 6f;
    public float leftEdge = -8f;
    public float rightEdge = 10f;
    [Min(0.05f)] public float maxLifetime = 8f;
    public GameObject landingEffect;
    public int landingSound = -1;

    private int heading;
    private int remainingReflections;

    protected virtual int ReflectionBudget => 1;

    protected override void Start()
    {
        theMovingWay = -1;
        if (TryGetComponent<Port41DirectionalBulletMover>(out var straightMover))
            straightMover.enabled = false;

        heading = isZombieBullet ? -1 : 1;
        remainingReflections = ReflectionBudget;
        base.Start();
    }

    protected override void Update()
    {
        if (GameAPP.theGameStatus != 0 || hasHitTarget)
            return;

        theExistTime += Time.deltaTime;
        bool inFlight = BulletMovement.TryAdvanceInLane(transform.position.x, speed * Time.deltaTime,
            leftEdge, rightEdge, ref heading, ref remainingReflections, out float x);
        Vector3 position = transform.position;
        position.x = x;
        transform.position = position;

        if (!inFlight || theExistTime >= Mathf.Max(0.05f, maxLifetime))
        {
            hasHitTarget = true;
            if (landingEffect != null)
                Instantiate(landingEffect, position, Quaternion.identity, transform.parent);
            if (landingSound >= 0)
                GameAPP.PlaySound(landingSound);
            Die();
        }
    }

    public override void HitLand()
    {
        if (Board.Instance != null)
            CreateParticle.SetParticle(7, transform.position, theBulletRow);
        EventManager.TriggerEvent(GameEvent.OnBulletHitLand, this);
        hasHitTarget = true;
        GameAPP.PlaySound(13);
        if (TryGetComponent<Collider2D>(out var col)) col.enabled = false;
        Die();
    }

    protected virtual void HitZombie(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1) return;
        zombie.TakeDamage(0, Mathf.Max(20, theBulletDamage));
        if (Board.Instance != null)
            CreateParticle.SetParticle(7, transform.position, zombie.theZombieRow);
        PlaySound(zombie);
    }
}
