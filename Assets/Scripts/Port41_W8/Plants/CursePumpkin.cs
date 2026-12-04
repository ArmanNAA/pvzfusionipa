using System.Collections.Generic;
using UnityEngine;

public class CursePumpkin : Pumpkin
{
    private const float CurseInterval = 7.5f;
    private const float TotalCurse = 1000f;
    private float curseCountdown;

    protected override void Awake()
    {
        base.Awake();
        isPumpkin = true;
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
        curseCountdown = CurseInterval;
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    protected override void Update()
    {
        base.Update();
        if (!this.IsPlantActive() || !isActiveAndEnabled || thePlantHealth <= 0 || board == null || GameAPP.theGameStatus != 0) return;
        curseCountdown -= Time.deltaTime;
        if (curseCountdown <= 0f)
        {
            curseCountdown += CurseInterval;
            ApplyCurse();
        }
    }

    public virtual void ApplyCurse()
    {
        if (board == null) return;
        var candidates = Lawnf.GetAllPlants(board);
        candidates.RemoveAll(p => p == this || p.isPot || p.isFly || p.isPumpkin || TypeMgr.IsLily(p));
        var inside = new HashSet<int>();
        foreach (var plant in candidates)
            if (plant.GetProtectingPumpkin() == this)
                inside.Add(plant.thePlantType);
        if (inside.Count > 0) candidates.RemoveAll(p => !inside.Contains(p.thePlantType));
        if (candidates.Count == 0) return;
        foreach (var plant in candidates)
            EffectManager.SetFixedCurse(plant, TotalCurse / candidates.Count);
    }

    public override void DieEvent(DieReason reason = DieReason.Default) => ApplyCurse();

    protected void DoPortExplosion(float radius = 2.5f)
    {
        if (board == null) return;
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z != null && z.theStatus != 1 && Vector2.Distance(z.transform.position, transform.position) <= radius)
                z.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 300));
        }
    }
}
