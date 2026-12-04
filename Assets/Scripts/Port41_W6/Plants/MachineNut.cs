using System.Collections.Generic;
using UnityEngine;

public class MachineNut : WallNut
{
    private bool _defenseStatus;
    private int machineType;

    protected override void Awake()
    {
        base.Awake();
        isNut = true;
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

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        LimHealth();

    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (this == null || board == null) return;
        if (machineType == 1)
        {
            Vector2 pos = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
            board.boardAction.CreateFreeze(pos + Vector2.up * 0.5f, 4f, true, 0);
        }
        else if (machineType == 2)
        {
            board.boardAction.CreateFireLine(thePlantRow, 1800, fromType: thePlantType);
        }
    }

    public override void InfluenceByIceShroom()
    {
        TurnStatus(1);
    }

    public virtual void Instead()
    {
        if (thePlantHealth > 0) Recover(Mathf.Max(50, thePlantMaxHealth / 4));
    }

    public virtual void LimHealth()
    {
        if (thePlantMaxHealth > 0 && thePlantHealth > thePlantMaxHealth)
            thePlantHealth = thePlantMaxHealth;
        if (_defenseStatus && thePlantHealth < Mathf.Max(1, thePlantMaxHealth / 6) && board != null)
            Recover(Mathf.Max(10, thePlantMaxHealth / 20));
    }

    public void TurnStatus(int type)
    {
        if (machineType != type) Recover(3000);
        machineType = type;
        FlashOnce();
        if (type != 1 && type != 2) return;
        for (int i = 0; i < Mathf.Min(3, transform.childCount); i++)
        {
            Transform layer = transform.GetChild(i);
            for (int variant = 0; variant < Mathf.Min(3, layer.childCount); variant++)
                layer.GetChild(variant).gameObject.SetActive(variant == type);
        }
    }
}
