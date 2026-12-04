using System.Collections.Generic;
using UnityEngine;

public class ObsidianImpZombie : Zombie
{
    protected override void Awake()
    {
        base.Awake();
        theStatus = 16;
        attributeCountDown = 1.0f;
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void AttributeEvent()
    {
        if (!Lawnf.TravelAdvanced(2005) || !isMindControlled) return;
        attributeCountDown = 1.0f;
        int selfCost = Mathf.Max(1, theMaxHealth / 20);
        if (theHealth > selfCost)
        {
            TakeDamage(0, selfCost);
        }
    }
    public override void BeSmall(float scale = 0.5f) { transform.localScale = Vector3.one * scale; }
    public virtual void CanAttack()
    {
        if (theStatus == 1 || board == null) return;
        if (anim != null && isAttacking) anim.SetBool("isAttacking", true);
    }
    public virtual void SetParticle()
    {
        CreateParticle.SetParticle(14, transform.position, Mathf.Clamp(theZombieRow, 0, 5));
    }


    public override void PlayEatSound()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        if (Lawnf.TravelAdvanced(19) && board != null)
        new BoardAction(board).SetDoom(Column, theZombieRow, false, position: transform.position, damage: 900);
        base.PlayEatSound();
    }
}
