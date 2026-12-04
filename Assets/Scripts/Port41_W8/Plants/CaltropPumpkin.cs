using System.Collections.Generic;
using UnityEngine;

public class CaltropPumpkin : Pumpkin
{
    private bool crashedFrame;

    protected override void Awake()
    {
        base.Awake();
        isPumpkin = true;
        isNut = true;
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
    }

    protected override void OnUpdate()
    {
        crashedFrame = false;
    }

    public override void Crashed()
    {
        if (crashedFrame || TravelRoguePlant.HasCrushProtection(this)) return;
        crashedFrame = true;
        TakeDamage(500);
        FlashOnce();
    }
}
