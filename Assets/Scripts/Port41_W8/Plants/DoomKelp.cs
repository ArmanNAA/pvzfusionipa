using System.Collections.Generic;
using UnityEngine;

public class DoomKelp : Tanglekelp
{
    private bool deathStarted;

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

    public override void Die(int reason = 0)
    {
        if (deathStarted) return;
        deathStarted = true;
        base.Die(reason);
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (board == null) return;
        new BoardAction(board).SetDoom(thePlantColumn, thePlantRow, setPit: false,
            damage: attackDamage, fromType: thePlantType);
    }
}
