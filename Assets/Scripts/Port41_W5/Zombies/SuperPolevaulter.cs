using System.Collections.Generic;
using UnityEngine;

public class SuperPolevaulter : PolevaulterZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    private float charge;
    private float chargeSpeedMultiplier = 1f;

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (theStatus == (int)ZombieStatus.Dying || chargeSpeedMultiplier == 1f) return;
        theSpeed *= chargeSpeedMultiplier;
        UnitVisualEffectBridge.GetOrAdd(gameObject).SetPlaybackSpeed(theSpeed);
    }

    protected override void JumpFail()
    {
        if (charge < 0.8f) base.JumpFail();
    }

    public override void JumpOver()
    {
        base.JumpOver();
        chargeSpeedMultiplier = 1f;
    }
    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        if (GameAPP.theGameStatus != 0 || theStatus != (int)ZombieStatus.Pol_run || theSpeed == 0f)
            return;

        charge = Mathf.Min(1f, charge + 0.1f * Time.fixedDeltaTime);
        chargeSpeedMultiplier = 1f + charge;
    }
}
