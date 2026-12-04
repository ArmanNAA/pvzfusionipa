using UnityEngine;

public class Bullet_ultimateStar : Bullet_star
{
    public bool skin;

    protected override void Awake()
    {
        base.Awake();
        track = true;
    }

    public override void InitData()
    {
        base.InitData();
        int idx = Random.Range(0, 2);
        if (transform.childCount > 0 && transform.GetChild(0).childCount >= 2)
        {
            var root = transform.GetChild(0);
            for (int i = 0; i < root.childCount; i++)
                root.GetChild(i).gameObject.SetActive(i == idx);
        }
    }

    protected override bool AllowHitAir() => true;

    public virtual void UpdateMoveWay()
    {
        theMovingWay = 6;
    }

    public virtual bool TryGetAirProjectile(out AirProjectile airProjectile)
    {
        airProjectile = null;
        return false;
    }

    protected override void StarTrackUpdate()
    {
        if (theMovingWay == -1 && TryGetComponent<Port41DirectionalBulletMover>(out var mover)
            && mover.isActiveAndEnabled)
            return;

        if (!TryGetComponent<Rigidbody2D>(out var body) || body.bodyType != RigidbodyType2D.Dynamic)
        {
            base.StarTrackUpdate();
            return;
        }

        theExistTime += Time.deltaTime;
        if (theExistTime > 10f)
        {
            Die();
            return;
        }
        TrackUpdate();
    }

    public virtual void TrackUpdate()
    {
        if (GameAPP.theGameStatus != 0 || IsDestructionRequested) return;
        if (TryGetComponent<Rigidbody2D>(out var rb) && rb.bodyType == RigidbodyType2D.Dynamic)
        {
            if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target) || !CanTrackZombie(target))
                zombie = GetNearestZombie() ?? FindStarTarget();
            if (zombie != null)
            {
                Vector2 dir = ((Vector2)zombie.transform.position - (Vector2)transform.position).normalized;
                rb.velocity = Vector2.Lerp(rb.velocity, dir * 10f, Time.deltaTime * 6f);
                return;
            }
            rb.velocity = Vector2.zero;
        }

        base.TrackUpdate();
        if (zombie == null) zombie = FindStarTarget();
    }

    public override void HitLand()
    {
        int row = Mathf.Clamp(theBulletRow, 0, 11);
        ParticleManager.Instance?.SetParticle(50, transform.position, row);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(33, transform.position, row);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z))
        {
            HitLand();
            return;
        }
        z.TakeDamage(0, theBulletDamage);
        FireZombie(zombie);
        ParticleManager.Instance?.SetParticle(50, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        PlaySound(z);
        Die();
    }
}
