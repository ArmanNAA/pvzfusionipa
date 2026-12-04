using System.Collections.Generic;
using UnityEngine;

public class ElephantZombie : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public override void KnockBack(float distance = 1f, int reason = 0)
    {
        AdjustPosition();
    }
    public virtual void KnockOthers()
    {
        if (theStatus != 1 && board != null)
        {
            foreach (var p in Lawnf.Get1x1Plants(Lawnf.GetColumnFromX(transform.position.x), theZombieRow))
                if (p != null) { p.TakeDamage(237); break; }
        }
    }


    protected override void BodyTakeDamage(int theDamage)
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        base.BodyTakeDamage(theDamage);
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }

    // One animation event receiver for the ground elephant family.
    [UnityEngine.Scripting.Preserve]
    protected override void PlayEatSound2()
    {
        if (TryGetComponent<ElephantAttackAnimationRelay>(out var relay))
            relay.PerformBite(this);
        else
            base.PlayEatSound2();
    }

    public override void PlayEatSound()
    {
        if (this == null || theStatus == 1) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        bool hasTarget = theAttackTarget != null;
        base.PlayEatSound();
        GameAPP.PlaySound(74, 0.5f, 1f);
        if (!hasTarget) KnockOthers();
    }
}
