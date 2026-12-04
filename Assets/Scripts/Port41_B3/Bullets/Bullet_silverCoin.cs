using UnityEngine;

public class Bullet_silverCoin : Bullet
{
    private bool IsSilver => theBulletType == 98;

    protected override void CheckZombie(GameObject zombie)
    {
        if (hasHitTarget || zombie == null || !zombie.TryGetComponent<Zombie>(out var target)
            || !BulletHitFilter.CanHitZombie(this, target))
            return;

        hasHitTarget = true;
        HitZombie(zombie);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        CreateParticle.SetParticle(IsSilver ? 67 : 44, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        CreateParticle.SetParticle(IsSilver ? 67 : 44, transform.position, theBulletRow);
        Board.Instance?.GetMoney(IsSilver ? 10f : 30f, allowOverMax: false);
        if (Lawnf.TravelAdvanced(21))
            FireZombie(zombie);
        else
            target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);

        PlaySound(target);
        Die();
    }
}
