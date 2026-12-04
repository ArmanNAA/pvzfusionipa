using UnityEngine;

public class BlackFootballZombie_b : BlackFootballZombie_a
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = 3f;
    }

    protected override void Update()
    {
        base.Update();
        // The ranged variant already drives the shared timer for its firing cadence.
        if (this is BlackFootballZombie_c2 || GameAPP.theGameStatus != 0
            || theStatus == 1 || beforeDying || theHealth <= 0f || attributeCountDown <= 0f)
            return;

        attributeCountDown = Mathf.Max(0f, attributeCountDown - Time.deltaTime);
        if (attributeCountDown == 0f) AttributeEvent();
    }

    public virtual void AttributeEvent()
    {
        if (Alive)
        {
            int repair = (int)((theMaxHealth + (float)theFirstArmorMaxHealth) * 0.05f);
            Recover(repair);
            if (theFirstArmor != null)
            {
                theFirstArmorHealth = Mathf.Min(theFirstArmorMaxHealth, theFirstArmorHealth + repair);
                FirstArmorBroken();
            }
        }
        attributeCountDown = 3f;
    }

    protected override int FirstArmorTakeDamage(int damage)
    {
        if (damage < theFirstArmorHealth)
        {
            theFirstArmorHealth -= damage;
            FirstArmorBroken();
            return 0;
        }

        // This variant keeps the helmet artwork after the armor pool is spent.
        int overflow = damage - theFirstArmorHealth;
        theFirstArmorHealth = 0;
        theFirstArmorType = 0;
        theFirstArmor = null;
        return overflow;
    }

    public override void PlayEatSound2()
    {
        GameAPP.PlaySound(8);
    }
}
