using System.Collections.Generic;
using UnityEngine;

public class FlagFootball : ZombieFootball
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    protected override void FirstArmorBroken()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        base.FirstArmorBroken();
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public virtual void OnRoll() { }

    protected void BeginRoll()
    {
        if (anim == null || theStatus == (int)ZombieStatus.Dying) return;
        foreach (var parameter in anim.parameters)
        {
            if (parameter.name == "roll" && parameter.type == AnimatorControllerParameterType.Trigger)
            {
                anim.SetTrigger(parameter.nameHash);
                this.ChangeStatus((int)ZombieStatus.Pol_jump);
                return;
            }
        }
    }
    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        if (GameAPP.theGameStatus == 0 && theStatus == (int)ZombieStatus.Football_beforeRoll &&
            anim != null && anim.GetBool("isAttacking"))
            BeginRoll();
    }
}
