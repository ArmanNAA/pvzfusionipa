using UnityEngine;

public class Bullet_smallIceSpark2 : Bullet_iceSpark
{
    protected override void Start()
    {
        base.Start();
        if (Lawnf.TravelAdvanced(AdvBuff.势如破竹))
            maxDistinctHits = int.MaxValue;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            base.HitZombie(zombie);
            return;
        }

        target.AddfreezeLevel(5);
        target.SetCold(1f);
        ParticleManager.Instance?.SetParticle(ParticleType.SnowPeaSplat, transform.position, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.IceAll, theBulletDamage, fromType);
        PlaySound(target);
        target.AddPoisonLevel();
    }
}
