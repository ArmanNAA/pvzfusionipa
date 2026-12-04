using System.Collections.Generic;
using UnityEngine;

public class SuperBlackFootball : BlackFlagFootball
{
    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
    }

    protected override void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    protected override int FirstArmorTakeDamage(int damage)
    {
        int armorHealth = theFirstArmorHealth;
        if (damage < armorHealth)
        {
            theFirstArmorHealth -= damage;
            FirstArmorBroken();
            return 0;
        }

        theFirstArmorHealth = 0;
        theFirstArmorType = 0;
        theFirstArmor = null;
        return damage - armorHealth;
    }

    public override void OnRoll()
    {
        var factory = CreateZombie.Instance;
        if (isMindControlled || board == null || factory == null) return;
        for (int row = 0; row < board.roadNum; row++)
            factory.SpawnCombatZombie(row, 256, 9.9f, mindControlled: false);
    }

    public override void PlayEatSound2()
    {
        GameAPP.PlaySound(8);
    }
}
