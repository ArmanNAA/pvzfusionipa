using System.Collections.Generic;
using UnityEngine;

public class TallFireNutZombie : WallNutZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void AttributeEvent()
    {
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, 1.5f))
        {
            if (col != null && col.TryGetComponent<Plant>(out var p) && p.thePlantRow == theZombieRow)
            {
                p.TakeDamage(80);
                p.FlashOnce();
            }
        }
    }
}
