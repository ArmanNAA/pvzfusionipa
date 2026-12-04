using System.Collections.Generic;
using UnityEngine;

public class IceZombie : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }

    protected override int FirstArmorTakeDamage(int damage)
    {
        if (damage < theFirstArmorHealth)
        {
            theFirstArmorHealth -= damage;
            FirstArmorBroken();
            return 0;
        }

        int overflow = damage - theFirstArmorHealth;
        if (theZombieType == (int)ZombieType.SnowConeZombie) Destroy(theFirstArmor);
        theFirstArmorHealth = 0;
        theFirstArmorType = 0;
        theFirstArmor = null;
        return overflow;
    }


    // These duration-only entry points represent the default status level.
    public override void SetCold(float time) { }
    public override void SetFreeze(float time) { }

    public virtual void FirstArmorBroken()
    {
        ZombieArmorCrackVisual.Apply(theFirstArmor, theFirstArmorHealth, theFirstArmorMaxHealth);
    }
}
