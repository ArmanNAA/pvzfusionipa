using UnityEngine;

public class Bullet_bigButter : Bullet_sunCabbage
{
    protected override void Start()
    {
        base.Start();
        maxDistinctHits = AdvantureData.GetResult(51, 2) ? 5 : 3;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        // The arc's terminal callback can deliver a target after the trigger already hit it.
        bool atArcEnd = hasHitTarget && hitTimes < maxDistinctHits;
        if (atArcEnd && !TryRecordDistinctHit(zombie))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        PlaySound(target);
        target.Buttered(4f, true);
        CreateParticle.SetParticle(44, transform.position, theBulletRow);
        if (atArcEnd) Die();
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(44, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
