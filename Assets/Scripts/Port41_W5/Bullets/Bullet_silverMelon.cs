using UnityEngine;

public class Bullet_silverMelon : Bullet_melon
{
    protected override void HitZombie(GameObject zombie)
    {
        ResolveImpact(zombie != null ? zombie.GetComponent<Zombie>() : null);
    }

    public override void HitLand()
    {
        ResolveImpact(null);
    }

    private void ResolveImpact(Zombie target)
    {
        if (IsDestructionRequested) return;

        int particle = theBulletType == 81 ? 70 : 71;
        int row = target != null ? target.theZombieRow : theBulletRow;
        CreateParticle.SetParticle(particle, transform.position, row);
        if (target != null)
            target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        AttackOtherZombie(target);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }
}
