using System.Collections.Generic;
using UnityEngine;

public class GreenGargantuar : Gargantuar
{
    private float _portSmashCooldown;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        if (_portSmashCooldown > 0f) _portSmashCooldown -= dt;
    }

    public virtual void CrashPlant()
    {
        if (theStatus == 1 || board == null) return;
        foreach (var p in Lawnf.Get1x1Plants(Lawnf.GetColumnFromX(transform.position.x), theZombieRow))
        {
            if (p != null) { p.TakeDamage(20); break; }
        }
    }
}
