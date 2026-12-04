using UnityEngine;

public class Bullet_peaCabbage : Bullet_peaMelon
{
    private bool impactStarted;

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested || impactStarted) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        impactStarted = true;
        int row = target.theZombieRow;
        target.TakeSourcedDamage(DamageType.NormalAll, theBulletDamage, fromType);
        ParticleManager.Instance?.SetParticle(0, transform.position, Mathf.Clamp(row, 0, 11));
        if (target != null) PlaySound(target);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested || impactStarted) return;
        impactStarted = true;
        ParticleManager.Instance?.SetParticle(0, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    public override void InitData()
    {
        base.InitData();
        if (TryGetComponent<Rigidbody2D>(out var rb)) rb.angularVelocity = 180f;
    }

    protected override void CheckZombie(GameObject zombie)
    {
        if (!IsDestructionRequested && !impactStarted)
            base.CheckZombie(zombie);
    }
}
