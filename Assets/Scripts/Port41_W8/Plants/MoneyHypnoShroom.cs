using System.Collections.Generic;
using UnityEngine;

public class MoneyHypnoShroom : Plant
{
    protected float _portProduceTimer;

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
        if (thePlantProduceInterval <= 0f) thePlantProduceInterval = 18f;
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        _portProduceTimer += Time.deltaTime;
        float pInterval = thePlantProduceInterval > 0f ? thePlantProduceInterval : 18f;
        if (_portProduceTimer >= pInterval)
        {
            _portProduceTimer = 0f;
            { if (board != null && CreateCoin.Instance != null) { CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0, transform.position); GameAPP.PlaySound(57, 0.4f, 1f); } }
        }
    }

    public override bool OnEat(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1) return false;
        zombie.SetMindControl();
        if (CreateItem.Instance != null)
            CreateItem.Instance.SetCoin(thePlantColumn, thePlantRow, thePlantType == 1450 ? 2 : 1, 0, transform.position);
        return true;
    }

    public virtual void OnEat()
    {
        OnEat(FindNearestZombieInRange(2.0f));
    }

    public virtual bool SuperSkill()
    {
        if (!this.IsPlantActive() || board == null) return false;
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(69, transform.position, thePlantRow);
        GameAPP.PlaySound(66, 0.5f, 1f);
        foreach (var z in Lawnf.GetZombiesByRow(thePlantRow))
            if (z != null && Lawnf.InLandStatus(z)) z.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 900));
        return true;
    }
}
