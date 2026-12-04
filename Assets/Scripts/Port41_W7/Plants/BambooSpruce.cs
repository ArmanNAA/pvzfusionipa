using System.Collections.Generic;
using UnityEngine;

public class BambooSpruce : SpruceShooter
{
    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override int SpruceBulletType => 151;

    protected override GameObject FireShot() => FirePortBullet();

    public virtual void CrashWithZombie(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1 || zombie.theZombieType == 244 || thePlantHealth <= 300)
            return;

        float health = zombie.theHealth + zombie.theFirstArmorHealth;
        if (health <= thePlantHealth)
        {
            TakeDamage((int)health);
            zombie.theHealth = 0f;
            zombie.theFirstArmorHealth = 0;
            zombie.theSecondArmorHealth = 0;
            zombie.Die();
        }
        else
        {
            int damage = thePlantHealth - 300;
            zombie.TakeSourcedDamage(DamageType.Shieldless, damage, (MixData.PlantType)thePlantType);
            TakeDamage(damage);
            UpdateText();
        }
        FlashOnce();
    }

    public virtual void CrashWithZombie()
    {
        CrashWithZombie(FindNearestZombieInRange(3.5f));
    }

    public override void Shoot1() { FirePortBullet(); }
}
