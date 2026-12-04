using System.Collections.Generic;
using UnityEngine;

public class BlackFootballZombie_a : Zombie
{
    protected SpriteRenderer r;

    protected override void Awake()
    {
        base.Awake();
        if (theFirstArmor != null) r = theFirstArmor.GetComponent<SpriteRenderer>();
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
        Destroy(theFirstArmor);
        theFirstArmorHealth = 0;
        theFirstArmorType = 0;
        theFirstArmor = null;
        return overflow;
    }

    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public virtual void PlayEatSound2() { GameAPP.PlaySound(Random.Range(0, 3)); }
}
