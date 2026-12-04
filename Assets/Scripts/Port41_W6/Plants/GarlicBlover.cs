using System.Collections.Generic;
using UnityEngine;

public class GarlicBlover : Blover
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
        EvolutionFogSystem.ClearFogTemporarily(30f);
    }

    public override void AnimBlow() { EvolutionFogSystem.ClearFogTemporarily(30f); }

    public override bool OnEat(Zombie zombie)
    {
        if (zombie == null || GameAPP.theGameStatus != 0) return false;
        zombie.SetCold(1.0f);
        zombie.KnockBack(1.2f);
        return true;
    }

    protected override void BlowZombie()
    {
        if (this == null) return;
        foreach (var z in Lawnf.GetAllZombies(board))
        {
        if (z != null && !z.isMindControlled && z.theStatus != 1)
        z.KnockBack(0.6f, 0);
        }
    }
}
