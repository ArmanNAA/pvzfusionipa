using System.Collections.Generic;
using UnityEngine;

public class BlackFootballZombie_c : BlackFootballZombie_b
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

    public virtual void AttackEffect(Plant plant)
    {
        if (plant != null) plant.TakeDamage(60);
    }
    public override void SetCold(float time) { }
    public override void SetFreeze(float time) { }

    public override void Buttered(float time = 4f, bool sprite = true)
    {
        theButterCountDown = 0f;
    }
    public override void KnockBack(float distance = 1f, int reason = 0)
    {
        AdjustPosition();
    }
    public override void PlayEatSound2()
    {
        GameAPP.PlaySound(8);
    }
}
