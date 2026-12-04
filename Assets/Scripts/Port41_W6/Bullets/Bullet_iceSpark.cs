using UnityEngine;

public class Bullet_iceSpark : Bullet_pierce
{
    protected override int PenetrationLimit =>
        Lawnf.TravelAdvanced(AdvBuff.势如破竹) ? int.MaxValue : base.PenetrationLimit;

    protected override bool PierceLobbedImpact => true;

    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = Mathf.Max(3, maxDistinctHits);
        damageType = 3;
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        ParticleManager.Instance?.SetParticle(ParticleType.SnowPeaSplat, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z))
        {
            HitLand();
            return;
        }
        IceSpark.ApplyIceSparkHit(this, z);
        PlaySound(z);
    }
}
