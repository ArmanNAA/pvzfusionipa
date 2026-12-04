using UnityEngine;

public class Bullet_helmetPea : Bullet_ironPea
{
    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target) || !TryBeginImpact()) return;

        ScareFootballZombie(target);
        target.TakeSourcedDamage(DamageType.Normal, Damage, fromType);
        ParticleManager.Instance?.SetParticle(18, transform.position, target.theZombieRow);
        PlaySound(target);
        Die();
    }

    internal static void ScareFootballZombie(Zombie target)
    {
        switch (target.theZombieType)
        {
            case 9:
            case 66:
            case 91:
            case 109:
                target.Scared(2f);
                break;
        }
    }
}
