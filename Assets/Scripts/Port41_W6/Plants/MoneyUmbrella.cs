using System.Collections.Generic;
using UnityEngine;

public class MoneyUmbrella : CornUmbrella
{
    protected float _portProduceTimer;
    protected float _portAuraTimer;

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

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (_portAuraTimer > 0f) _portAuraTimer -= Time.deltaTime;
        if (_portAuraTimer <= 0f)
        {
            _portAuraTimer = 0.5f;
        }
        _portProduceTimer += Time.deltaTime;
        float pInterval = thePlantProduceInterval > 0f ? thePlantProduceInterval : 18f;
        if (_portProduceTimer >= pInterval)
        {
            _portProduceTimer = 0f;
            { if (board != null && CreateCoin.Instance != null) { CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0, transform.position); GameAPP.PlaySound(57, 0.4f, 1f); } }
        }
    }

    public virtual void AnimSuperShoot()
    {
        if (board == null) return;
        GameAPP.PlaySound(106, 0.5f, 1f);
        foreach (var c in Physics2D.OverlapCircleAll(transform.position, 3f))
        {
            if (c != null && c.TryGetComponent<Zombie>(out var z) && Lawnf.InLandStatus(z))
            {
                z.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 300));
                if (CreateItem.Instance != null)
                    CreateItem.Instance.SetCoin(thePlantColumn, thePlantRow, TypeMgr.IsBigZombie((ZombieType)z.theZombieType) ? 36 : 38, 1, z.transform.position);
            }
        }
    }
    public virtual void ConvertZombie()
    {
        if (GameAPP.theGameStatus != 0) return;
        Port41ContentBootstrap.AddMoneySafe(25);
        CreateParticle.SetParticle(69, transform.position, Mathf.Clamp(thePlantRow, 0, 5));
    }
    public override void OnCreate(int theColumn, int theRow)
    {
        if (board != null) board.EnsureGridSystem();
    }
    public virtual bool SuperSkill()
    {
        if (board == null) return false;
        CreateParticle.SetParticle(69, transform.position, thePlantRow);
        GameAPP.PlaySound(66, 0.5f, 1f);
        AnimSuperShoot();
        return true;
    }

    public override void Block(Bullet bullet)
    {
        base.Block();
        if (bullet != null) bullet.Die();
        if (CreateItem.Instance != null)
        {
            CreateItem.Instance.SetCoin(thePlantColumn, thePlantRow, 38, 1, transform.position);
            CreateItem.Instance.SetCoin(thePlantColumn, thePlantRow, 38, 1, transform.position);
        }
        GameAPP.PlaySound(97, 0.5f, 1f);
    }

    protected override void BlockEffect(Zombie zombie)
    {
        base.BlockEffect(zombie);
        var pot = GetUmbrellaPot();
        if (pot != null) pot.Recover(20);
        ConvertZombie();
    }
}
