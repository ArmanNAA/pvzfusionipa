using UnityEngine;

public class Bullet_pea_curse : Bullet
{
    private const int MaxHitCount = 10000;
    private bool returningLeft;

    protected override void Update()
    {
        if (GameAPP.theGameStatus != 0 || IsDestructionRequested) return;

        if (returningLeft)
            transform.position += Vector3.left * (StraightSpeed * Time.deltaTime);
        else
            base.Update();

        if (!isZombieBullet && theMovingWay == 0) MoveDieUpdate(transform.position);
    }

    protected override void CheckZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;
        if (!target.HasBuff(EffectType.ZombieCurse))
        {
            base.CheckZombie(zombie);
            return;
        }

        bool sameLane = isZombieBullet || (theMovingWay != 2 && !FreeAim);
        if (BulletHitFilter.CanHitZombie(this, target, sameLane) && ++hitTimes >= MaxHitCount) Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target) || target.HasBuff(EffectType.ZombieCurse))
            return;

        target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        ParticleManager.Instance?.SetParticle(116, transform.position, target.theZombieRow);
        PlaySound(target);
        new ZombieCurseEffect(target).OnStart();
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        ParticleManager.Instance?.SetParticle(116, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void MoveDieUpdate(Vector2 currentPosition)
    {
        var layout = Board.Instance?.SceneLayout;
        if (layout == null)
        {
            base.MoveDieUpdate(currentPosition);
            return;
        }

        if (currentPosition.x < layout.Bounds.xMin) returningLeft = false;
        if (currentPosition.x > layout.Bounds.xMax) returningLeft = true;
        if (currentPosition.y < layout.Bounds.yMin - 4f || currentPosition.y > layout.Bounds.yMax + 10f) Die();
    }
}
