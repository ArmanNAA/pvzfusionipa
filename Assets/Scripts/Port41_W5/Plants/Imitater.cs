using System.Collections.Generic;
using UnityEngine;

public class Imitater : Present
{
    public bool star;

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
    }

    public virtual void AnimExplode()
    {
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(thePlantRow, 0, 5));
        var onCell = Lawnf.Get1x1Plants(thePlantColumn, thePlantRow);
        if (onCell != null)
        {
            foreach (var p in onCell)
            {
                if (p != null && p != this && !TypeMgr.IsWaterPlant((MixData.PlantType)p.thePlantType))
                {
                    Lawnf.SetDroppedCard(transform.position, (MixData.PlantType)p.thePlantType, 0);
                    break;
                }
            }
        }
        Die();
    }
    public override void AttributeEvent()
    {
        var a = anim; if (a != null) a.Play("explode");
    }
    public virtual bool OnStarUp()
    {
        AnimExplode();
        return true;
    }
}
