using UnityEngine;

public class Bullet_cabbage_fire : Bullet_cabbage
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
        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        ParticleManager.Instance?.SetParticle(116, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        if (target != null) PlaySound(target);
        CabbageFume.RelayLobImpact(this, target.board);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested || impactStarted) return;
        impactStarted = true;
        ParticleManager.Instance?.SetParticle(116, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    public override void InitData()
    {
        base.InitData();
        transform.localScale = Vector3.one;
    }
}
