using System.Collections.Generic;
using UnityEngine;

public class SuperCaltrop : Caltrop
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
    }

    protected override void AnimAttack()
    {
        if (board == null) return;
        int dmg = attackDamage;
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, 1.5f))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && z.theZombieRow == thePlantRow && Lawnf.InLandStatus(z))
                z.TakeDamage(0, dmg);
        }
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }

    public override void Crashed()
    {
        if (TravelRoguePlant.HasCrushProtection(this)) return;
        FlashOnce();
        Die();
    }

    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<Zombie>(out var z) && z.theZombieRow == thePlantRow && Lawnf.InLandStatus(z))
        {
            if (thePlantAttackCountDown <= 0f)
            {
                thePlantAttackCountDown = 0.5f;
                z.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 40));
            }
        }
    }
}
