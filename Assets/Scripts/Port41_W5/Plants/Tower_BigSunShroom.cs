using System.Collections.Generic;
using UnityEngine;

public class Tower_BigSunShroom : TowerProducer, ISunCollector
{
    public float attackTimer;
    public float attackInterval;
    public float amplifier = 0.3f;

    protected float _portAttackTimer;
    protected float _portProduceTimer;
    private int storedSun;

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

    public void ChargeBySun(CoinSun sun)
    {
        if (GameAPP.theGameStatus != 0 || sun == null) return;
        sun.action -= SunAction;
        sun.action += SunAction;
    }
    public virtual void ChargeBySun()
    {
        if (GameAPP.theGameStatus != 0) return;
        amplifier += 0.25f;
    }
    public override string GetUniqueText()
    {
        return $"{amplifier * 100f:F2}%";
    }
    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => storedSun.ToString());
    }
    public void SunAction(int value)
    {
        if (value > 0 && this != null)
            storedSun += (int)(value * (1f + amplifier));
    }

    public override void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        switch (towerUpgradeType)
        {
            case TowerUpgradeType.Upgraded:
                SetSpeed(attackSpeed + 0.5f);
                break;
            case TowerUpgradeType.BranchA:
                SetSpeed(attackSpeed + 2f);
                break;
            case TowerUpgradeType.BranchB:
                amplifier += 0.3f;
                break;
        }
        base.Upgrade(towerUpgradeType);
    }

    public override void Upgrade() => Upgrade(TowerUpgradeType.Upgraded);

    public void OnCollectSun(int value)
    {
        if (board != null) board.theSun += Mathf.Max(0, value);
    }

    protected override void ProduceSun()
    {
        var factory = CreateItem.Instance;
        if (GameAPP.theGameStatus != 0 || board == null || factory == null) return;

        factory.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.NormalSun, 2);
        if (storedSun > 25)
        {
            do
            {
                factory.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.NormalSun, 2);
                storedSun -= 25;
            }
            while (storedSun >= 25);
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.3f, 1f);
    }
}
