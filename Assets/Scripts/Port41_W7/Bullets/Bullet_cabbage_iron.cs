using UnityEngine;

public class Bullet_cabbage_iron : Bullet_cabbage
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        CreateParticle.SetParticle(18, transform.position, target.theZombieRow);
        PlaySound(target);
        CabbageFume.RelayLobImpact(this, target.board);
        Die();
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(18, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
