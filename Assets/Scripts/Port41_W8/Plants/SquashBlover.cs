using System.Collections.Generic;
using UnityEngine;

public class SquashBlover : Plant
{
    protected override void Awake()
    {
        base.Awake();
        isFly = true;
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

    public virtual void AnimSquash()
    {
        if (board != null && GameAPP.theGameStatus == 0)
        {
            var target = Lawnf.GetNearestZombie(transform.position, thePlantRow, 0.7f);
            if (target != null) target.TakeDamage(0, 14);
        }
        GameAPP.PlaySound(14);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!this.IsPlantActive() || board == null || GameAPP.theGameStatus != 0) return;
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, 2.2f))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && z.theZombieRow == thePlantRow && Lawnf.InLandStatus(z))
            {
                z.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 20));
                break;
            }
        }
    }
}
