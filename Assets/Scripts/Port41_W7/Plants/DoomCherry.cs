using System.Collections.Generic;
using UnityEngine;

public class DoomCherry : Plant
{
    private bool cherryExploded;
    private bool doomExploded;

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
        this.SetAttributeCountdown(1.5f);
        AnimExplode();
    }

    public virtual void AnimExplode()
    {
        if (cherryExploded || board == null) return;
        cherryExploded = true;
        Vector2 origin = shadow != null ? shadow.transform.position : transform.position;
        board.boardAction.CreateCherryExplode(origin, thePlantRow, damage: 1800, fromType: thePlantType,
            action: _ => this.AddAttributeCount(1));
    }

    public override void AttributeEvent()
    {
        if (doomExploded || board == null) return;
        doomExploded = true;
        Board owner = board;
        int column = thePlantColumn;
        int row = thePlantRow;
        int source = thePlantType;
        int damage = attackDamage > 0 ? attackDamage : 1800;
        int doomDamage = damage + damage * this.GetAttributeCount() / 6;
        Die();
        owner.boardAction.SetDoom(column, row, true, damage: doomDamage, fromType: source);
    }

    public override void Crashed()
    {
        if (isCrashed || TravelRoguePlant.HasCrushProtection(this)
            || this.TryProtectByCaltropPumpkin(currentCrashAttacker)) return;
        isCrashed = true;
        AttributeEvent();
    }
}
