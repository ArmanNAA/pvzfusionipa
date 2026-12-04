using System.Collections.Generic;
using UnityEngine;

public class UltimateMachineNut : WallNut
{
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
        EventManager.AddListener_obj(GameEvent.OnPlantRecover, OnPlantRecover, this);
    }

    public override void TakeDamage(int damage) => base.TakeDamage(Mathf.Min(damage, 1000));

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveOwner(this);
    }

    protected override bool Instead(int damage) => false;

    public virtual void Instead()
    {
        Instead(0);
    }

    public virtual void LimHealth()
    {
        thePlantHealth = Mathf.Min(thePlantHealth, 1000000000);
    }

    public void OnPlantRecover(object obj)
    {
        if (board != null && obj is Plant plant && plant != null
            && plant.board == board && plant.thePlantRow == thePlantRow)
            OnPlantRecover();
    }
    public virtual void OnPlantRecover()
    {
        if (GameAPP.theGameStatus != 0 || thePlantHealth <= 0) return;
        this.GetShield(50f);
    }
}
