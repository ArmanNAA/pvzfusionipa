using System.Collections.Generic;
using UnityEngine;

public class YellowGargantuar : Gargantuar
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

    public new Zombie AnimThrow()
    {
        base.AnimThrow();
        transform.Translate(Vector3.left * 0.25f);
        return null;
    }
}
