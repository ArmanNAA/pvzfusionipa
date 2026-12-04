using System.Collections.Generic;
using UnityEngine;

public class ImitateWheat : Plant
{
    protected override void Awake()
    {
        base.Awake();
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
        var eff = new ImitateEffect(this, 3.0f);
        this.GetEffects()[eff.EffectType] = eff;
    }
}
