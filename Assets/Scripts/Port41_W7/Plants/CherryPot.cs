using System.Collections.Generic;
using UnityEngine;

public class CherryPot : Pot
{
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

    public virtual void RecoverAll()
    {
        RecoverAll(true);
    }

    public virtual void RecoverAll(bool real)
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (!CanReceiveRecovery(plant)) continue;
            plant.Recover(20);
            if (CanMixFrom(MixData.PlantType.CherryBomb, plant))
                EffectManager.SetEffect(plant, EffectType.CherryFastShoot, 5f, 0.5f);
        }
    }

    protected static bool CanReceiveRecovery(Plant plant)
        => plant != null && plant.thePlantHealth > 0 && !plant.isFly && !TypeMgr.FlyingPlants(plant.thePlantType);

    protected static bool CanMixFrom(MixData.PlantType ingredient, Plant plant)
    {
        var descendants = PlantMixTreeManager.GetTree(ingredient)?.AllDescendants;
        return descendants != null && descendants.Exists(node => (int)node.PlantType == plant.thePlantType);
    }
}
