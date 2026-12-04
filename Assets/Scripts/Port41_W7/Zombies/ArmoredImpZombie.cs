using System.Collections.Generic;
using UnityEngine;

public class ArmoredImpZombie : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying || !isMindControlled) return;
        attributeCountDown -= Time.deltaTime;
        if (attributeCountDown <= 0f) AttributeEvent();
    }

    public virtual void AttributeEvent()
    {
        if (!Lawnf.TravelAdvanced(19) || !isMindControlled || theStatus == (int)ZombieStatus.Dying) return;
        attributeCountDown = 1f;
        theHealth -= theMaxHealth / 10;
        TakeDamage((int)DamageType.Normal, 1);
    }

    public override void BeSmall(float scale = 0.7f) => Die(2);

    public virtual void ChangeArmSpirte(GameObject arm)
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), arm != null ? arm : gameObject);
    }

    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }


    public override void PlayEatSound()
    {
        if (Lawnf.TravelAdvanced(19) && isMindControlled && board != null
            && theStatus != (int)ZombieStatus.Dying)
        {
            int damage = (int)System.Math.Min(CurrentAllHealth, int.MaxValue);
            new BoardAction(board).SetDoom(Column, theZombieRow, false, damage: damage, fromType: 268);
            Die(2);
            return;
        }

        base.PlayEatSound();
    }
}
