using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class PineFurnace : Plant
{
    public static readonly Dictionary<PlantType, PlantType> mixDic = new Dictionary<PlantType, PlantType>
    {
        { (PlantType)36, (PlantType)1223 }, { (PlantType)33, (PlantType)1224 },
        { (PlantType)37, (PlantType)1225 }, { (PlantType)38, (PlantType)1226 },
        { (PlantType)1227, (PlantType)1234 }, { (PlantType)39, (PlantType)1265 },
        { (PlantType)40, (PlantType)1480 }, { (PlantType)41, (PlantType)1481 },
        { (PlantType)42, (PlantType)1482 }, { (PlantType)43, (PlantType)1483 }
    };

    protected override void Awake()
    {
        base.Awake();
        SetAttributeCountdown(3f);
    }

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        EvolutionSnowSystem.RegisterWarmthPlant(this, 1);
    }

    protected void MeltNearbyIce(int radius, bool reward)
    {
        foreach (var node in board.griditemArray)
        {
            if (node == null || !node.TryGetComponent<FreezedPlant>(out var ice) ||
                Mathf.Abs(ice.theItemRow - thePlantRow) > radius || Mathf.Abs(ice.theItemColumn - thePlantColumn) > radius) continue;
            ice.TakeDamage((int)(ice.maxHealth * .25f + 1f), null);
            if (reward) CreateItem.Instance?.SetCoin(ice.theItemColumn, ice.theItemRow, 0, 0);
        }
    }

    public override void AttributeEvent()
    {
        if (board == null) return;
        SetAttributeCountdown(3f);
        MeltNearbyIce(AdvantureData.GetResult(61, 1) ? 1 : 0, true);
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (plant == null || plant == this || !mixDic.TryGetValue((PlantType)plant.thePlantType, out var fusion)) continue;
            var ingredient = (PlantType)plant.thePlantType;
            plant.Die((int)DieReason.ByMix);
            Die((int)DieReason.ByMix);
            var unit = board.createPlant.SetPlant(thePlantColumn, thePlantRow, (int)fusion, isFreeSet: true);
            if (unit == null || !unit.TryGetComponent<Plant>(out var result) || result is SuperFurnace) return;
            result.SetAttributeCount((int)(PlantDataManager.GetPlantData((int)ingredient).cardPrice * .34f));
            if (result is AdvancedFurnuce advanced) advanced.type = ingredient;
            result.StartCoroutine(MixAward(result));
            return;
        }
    }

    private static IEnumerator MixAward(Plant plant)
    {
        var interval = new WaitForSeconds(1f);
        while (plant != null && plant.thePlantHealth > 0)
        {
            CreateItem.Instance?.SetCoin(plant.thePlantColumn, plant.thePlantRow, (int)ItemType.LittleSun, 0);
            GameAPP.PlaySound(Random.Range(3, 5), .5f);
            yield return interval;
        }
    }
}
