using System.Collections.Generic;
using UnityEngine;

public class ElephantZombie_a : ElephantZombie
{
    private int biteCount;
    protected bool InOrdinaryBite { get; private set; }

    [UnityEngine.Scripting.Preserve]
    protected override void PlayEatSound2()
    {
        InOrdinaryBite = true;
        try { base.PlayEatSound2(); }
        finally { InOrdinaryBite = false; }
    }

    public override void PlayEatSound()
    {
        if (theStatus == 1) return;
        bool hadTarget = theAttackTarget != null;
        base.PlayEatSound();
        if (hadTarget && !InOrdinaryBite && !isMindControlled)
            KnockOthers();
    }

    public override void KnockOthers()
    {
        if (InOrdinaryBite) return;
        Vector2 origin = shoot != null ? (Vector2)shoot.position : Position;
        var displaced = new HashSet<Zombie>();
        foreach (var contact in Physics2D.OverlapCircleAll(origin, 1.5f, LayerMask.GetMask("Zombie")))
        {
            if (BulletHitFilter.TryResolveZombie(contact, out var target) && target != this &&
                target.theZombieRow == theZombieRow && target.theHealth > 0 &&
                Lawnf.InPcLandStatus(target.theStatus) && !TypeMgr.IsGargantuar(target.theZombieType) &&
                displaced.Add(target))
                target.RealKnockBack(-1f);
        }
    }

    public override void SetMindControl(bool mustControl = false) { }

    public override void SetMindControl(int controlLevel) { }

    protected void AdvanceSpecialBite()
    {
        if (biteCount++ != 10) return;
        biteCount = 0;
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("attack2");
    }
}
