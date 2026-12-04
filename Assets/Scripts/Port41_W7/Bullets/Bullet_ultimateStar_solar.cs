using UnityEngine;

public class Bullet_ultimateStar_solar : Bullet_ultimateStar
{
    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        ParticleManager.Instance?.SetParticle(ParticleType.StarSplat, transform.position,
            Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        if (target is IAirCrashable crashable)
            crashable.OnAirCrash();

        target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        int row = target.board != null ? target.board.VisualRow(target.theZombieRow) : target.theZombieRow;
        ParticleManager.Instance?.SetParticle(ParticleType.StarSplat, transform.position, row);
        PlaySound(target);
        Die();
    }

    public virtual void UpdateMoveWay()
    {
        theMovingWay = 6;
    }
}
