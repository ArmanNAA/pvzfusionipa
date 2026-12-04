using System.Collections.Generic;
using UnityEngine;

public class Drown_b : Drown_a
{
    protected override bool LeavesBrokenArmor => true;

    public override void AnimThrow()
    {
        if (!CanThrow) return;
        var projectile = GetDrownWeapon();
        var targets = new List<Plant>(GetThrowTargets());
        if (targets.Count > 0)
            AimTrident(projectile, targets[Random.Range(0, targets.Count)], 100);
    }
}
