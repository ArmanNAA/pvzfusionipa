using System.Collections.Generic;
using UnityEngine;

public class PeaSquash : Squash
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

    protected override void AttackZombie()
    {
        if (board == null) return;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 120);
        foreach (var col in Physics2D.OverlapBoxAll(transform.position + Vector3.right * 1.5f, new Vector2(4.2f, 2f), 0f))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && z.theZombieRow == thePlantRow && Lawnf.InLandStatus(z))
                z.TakeDamage(0, dmg);
        }
        GameAPP.PlaySound(57, 0.5f, 1f);
    }
}
