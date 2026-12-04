using UnityEngine;

public class Bullet_cabbage_portal : Bullet_cabbage
{
    private int penetrationLimit = 1;

    protected override void HitResolvedZombie(Zombie target)
    {
        if (!TryRecordDistinctHit(target.gameObject)) return;
        hitTimes++;
        HitZombie(target.gameObject);
        hasHitTarget = hitTimes >= penetrationLimit;
        if (hasHitTarget) Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        Vector2 velocity = GetLobVelocity();
        if (target.HasBuff(EffectType.Portal) && penetrationLimit < 3 && velocity.y < 0f)
        {
            velocity = penetrationLimit >= 2
                ? new Vector2(velocity.x, -velocity.y)
                : new Vector2(velocity.x * 0.5f, -velocity.y * 0.5f);
            penetrationLimit++;
            ContinueLob(velocity);
        }

        target.SetPortaled(1.5f);
        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        CreateParticle.SetParticle(97, transform.position, target.theZombieRow);
        PlaySound(target);
        CabbageFume.RelayLobImpact(this, target.board);
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(97, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
