using UnityEngine;

public class Bullet_silverCabbage : Bullet_cabbage
{
    public bool miusa;

    public override void InitData()
    {
        base.InitData();
        miusa = false;
    }

    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        if (miusa && target.theHealth + target.theFirstArmorHealth <= 300)
            target.TakeSourcedDamage(DamageType.MaxDamage, 1_000_000, fromType);
        else
            target.TakeSourcedDamage(DamageType.Shieldless, Damage, fromType);

        CreateParticle.SetParticle(theBulletType == 74 ? 67 : 44, transform.position, theBulletRow);
        PlaySound(target);
        Die();
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(theBulletType == 74 ? 67 : 44, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
