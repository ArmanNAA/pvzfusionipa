using System.Collections.Generic;
using UnityEngine;

public class BlueGargantuar : Gargantuar
{
    private float _portSmashCooldown;

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();
        theOriginSpeed *= 2f;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        if (_portSmashCooldown > 0f) _portSmashCooldown -= dt;
    }
}
