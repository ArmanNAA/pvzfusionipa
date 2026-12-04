using System.Collections.Generic;
using UnityEngine;

public class ScaredyPot : Pot
{
    public GameObject tear;

    private float _checkTimer;

    protected override void Awake()
    {
        base.Awake();
        isPot = true;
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
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        _checkTimer += Time.deltaTime;
        if (_checkTimer >= 0.4f)
        {
            _checkTimer = 0f;
            Check();
        }
    }

    public virtual void Check()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        bool scared = FindNearestZombieInRange(4.0f, true) != null;
        if (tear != null) tear.SetActive(scared);
        if (!scared)
        {
            foreach (var p in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
            {
                if (p != null && p != this && !p.isPot && !p.isPumpkin && p.thePlantAttackInterval > 0.25f)
                {
                    p.thePlantAttackCountDown = Mathf.Max(0f, p.thePlantAttackCountDown - 0.15f);
                }
            }
        }
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveOwner(this);
        EvolutionFogSystem.UnregisterLightPlant(this);
        if (board != null)
            AoeDamage.SmallBomb(transform.position, 2.0f, LayerMask.GetMask("Zombie"), thePlantRow, Port41ContentBootstrap.GetPlantAttackDamage(this, 300), thePlantType);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!this.IsPlantActive() || board == null || GameAPP.theGameStatus != 0) return;
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, 2.2f))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && z.theZombieRow == thePlantRow && Lawnf.InLandStatus(z))
            {
                z.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 20));
                break;
            }
        }
    }
}
