using System.Collections.Generic;
using UnityEngine;

public class BedRockSnowZombie : SnowZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public override void TakeDamage(int theDamageType, int theDamage)
    {
        if (isMindControlled)
            base.TakeDamage(theDamageType, theDamage);
        else if (theStatus != 1 && !IsAwaitingVisibleEntrance)
            flashTime = 0.2f;
    }

    public override void SetFreeze(float time) { }

    public override void SetCold(float time) { }

    public override void Buttered(float time = 4f, bool sprite = true) { }

    public override void ChangeArmSpirte() { }

    protected override void ChangeArmSpirte(GameObject arm) { }

    public override void KnockBack(float distance = 1f, int reason = 0) { }

    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        if (theStatus == 1 || GameAPP.theGameStatus != 0) return;
        if (theHealth > 0f) theSpeed = Mathf.Max(0.35f, theSpeed);
    }

    public override void SetMindControl(bool mustControl = false)
    {
        base.SetMindControl(mustControl);
        Lawnf.SetZombieHealth(this, 1f);
    }

    protected override void DieEvent()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        if (Random.value < 0.25f) Lawnf.SetDroppedCard(transform.position, 0);
    }
}
