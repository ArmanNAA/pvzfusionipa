using System.Collections.Generic;
using UnityEngine;

public class Tower_sunShroom : TowerProducer
{
    public float attackTimer;
    public float attackInterval;

    protected float _portAttackTimer;
    protected float _portProduceTimer;
    private bool grown;

    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 120f;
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
        if (GameAPP.theGameStatus == 0 && this.IsPlantActive() && !grown && attributeCountdown <= 0f)
            Grow();
    }

    public override void AttributeEvent()
    {
        if (!grown)
            Grow();
    }

    public virtual void Grow()
    {
        if (grown) return;
        grown = true;
        if (anim != null) anim.SetTrigger("grow");
        GameAPP.PlaySound(56, 0.5f, 1f);
    }

    public override void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        if (towerUpgradeType == TowerUpgradeType.Upgraded)
            SetSpeed(attackSpeed + 0.5f);
        else if (towerUpgradeType == TowerUpgradeType.BranchA)
        {
            Grow();
            ProduceSun();
        }
        base.Upgrade(towerUpgradeType);
    }

    public override void Upgrade() => Upgrade(TowerUpgradeType.Upgraded);

    protected override void ProduceSun()
    {
        var factory = CreateItem.Instance;
        if (GameAPP.theGameStatus != 0 || board == null || factory == null) return;

        var sun = grown ? ItemType.SmallSun : ItemType.LittleSun;
        factory.SetCoin(thePlantColumn, thePlantRow, (int)sun, 0);
        if (upgradeType == TowerUpgradeType.BranchB)
            factory.SetCoin(thePlantColumn, thePlantRow, (int)sun, 0);
        GameAPP.PlaySound(Random.Range(3, 5), 0.3f, 1f);
    }
}
