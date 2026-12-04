using UnityEngine;

public class Bullet_ironPea_curse : Bullet
{
    private bool impactStarted;

    protected override void HitPlant(GameObject plant)
    {
        if (IsDestructionRequested || impactStarted) return;
        if (plant == null || !plant.TryGetComponent<Plant>(out var target))
        {
            HitLand();
            return;
        }

        impactStarted = true;
        int row = target.thePlantRow;
        EffectManager.SetEffect(target, EffectType.Curse, 1f);
        target.TakeDamage(theBulletDamage);
        if (target != null) target.FlashOnce();
        FinishImpact(row);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested || impactStarted) return;
        impactStarted = true;
        FinishImpact(theBulletRow);
    }

    private void FinishImpact(int row)
    {
        ParticleManager.Instance?.SetParticle(152, transform.position, row);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
