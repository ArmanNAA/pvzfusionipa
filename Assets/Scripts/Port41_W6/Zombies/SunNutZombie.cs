using System.Collections.Generic;
using UnityEngine;

public class SunNutZombie : WallNutZombie
{
    private float timer = 1.0f;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        timer -= dt;
        if (timer <= 0f)
        {
            timer = 1.0f;
            if (theHealth < theMaxHealth) Recover(5f);
        }
    }

    public virtual void AttributeEvent()
    {
        if (CreateCoin.Instance != null) CreateCoin.Instance.SetCoin(Lawnf.GetColumnFromX(transform.position.x), theZombieRow, 0, 0, transform.position);
    }
    public virtual void CheckMix()
    {
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, 1.2f))
        {
            if (col != null && col.TryGetComponent<Plant>(out var p) && p.thePlantRow == theZombieRow)
                p.TakeDamage(40);
        }
    }
}
