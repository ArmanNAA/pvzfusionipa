using System.Collections.Generic;
using UnityEngine;

public class SniperLily : LilyPad
{
    protected override void Awake()
    {
        base.Awake();
        isLily = true;
        isShort = true;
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
        EventManager.AddListener_obj(GameEvent.OnPlantShoot, OnPlantShootObj, this);
    }

    private void OnPlantShootObj(object obj)
    {
        if (obj is Plant p && p != null && p.thePlantColumn == thePlantColumn && p.thePlantRow == thePlantRow)
            OnPlantShoot();
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        Lawnf.SetDroppedCard(transform.position, (MixData.PlantType)thePlantType);
        EventManager.RemoveListener(GameEvent.OnPlantShoot, OnPlantShootObj);
    }
    public virtual void MixUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        var gs = GridSystem.GetOrCreate(board);
        var g = gs?.GetGrid(thePlantColumn, thePlantRow);
        if (g == null || g.plants == null) return;
        foreach (var p in g.plants)
        {
            if (p != null && p != this && p.thePlantAttackCountDown > 0f)
                p.thePlantAttackCountDown = Mathf.Max(0f, p.thePlantAttackCountDown - Time.deltaTime * 0.25f);
        }
    }
    public virtual void OnPlantShoot()
    {
        { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 0, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } }
    }
}
