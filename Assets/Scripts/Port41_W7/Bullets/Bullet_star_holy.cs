using UnityEngine;

public class Bullet_star_holy : Bullet_star
{
    public override void InitData()
    {
        base.InitData();
        hasHitTarget = false;
        track = true;
        if (transform.childCount > 0)
            transform.GetChild(0).localScale = Vector3.one * 1.25f;
    }

    public virtual bool TryGetAirProjectile(out AirProjectile airProjectile)
    {
        airProjectile = null;
        return false;
    }

    protected override void Update()
    {
        base.Update();
    }

    public virtual void TrackUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        base.TrackUpdate();
        if (zombie == null) zombie = FindStarTarget();
        if (zombie != null && TryGetComponent<Rigidbody2D>(out var rb))
        {
            Vector2 dir = ((Vector2)zombie.transform.position - (Vector2)transform.position).normalized;
            rb.velocity = Vector2.Lerp(rb.velocity, dir * Mathf.Max(6f, rb.velocity.magnitude), Time.deltaTime * 6f);
        }
    }

    public override void HitLand()
    {
        int row = Mathf.Clamp(theBulletRow, 0, 11);
        ParticleManager.Instance?.SetParticle(44, transform.position, row);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(33, transform.position, row);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        int damage = target.theStatus == (int)ZombieStatus.Flying
            ? (int)System.Math.Min((long)theBulletDamage * 10, int.MaxValue)
            : theBulletDamage;
        target.TakeSourcedDamage(DamageType.Normal, damage, fromType);
        int row = target.board != null ? target.board.VisualRow(target.theZombieRow) : target.theZombieRow;
        ParticleManager.Instance?.SetParticle(ParticleType.StarSplat, transform.position, row);
        PlaySound(target);
        Die();
    }
}
