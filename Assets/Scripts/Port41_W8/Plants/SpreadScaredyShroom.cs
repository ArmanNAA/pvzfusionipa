using System.Collections.Generic;
using UnityEngine;

public class SpreadScaredyShroom : Plant
{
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
        var factory = board?.createPlant;
        if (factory == null) return;

        const int puffSeed = (int)MixData.PlantType.SmallPuff;
        int puffCount = 1;
        Die();
        foreach (Plant plant in Lawnf.GetAllPlants(board))
        {
            if (plant.thePlantType != puffSeed || plant.thePlantColumn != thePlantColumn
                || plant.thePlantRow != thePlantRow)
                continue;
            puffCount++;
            plant.Die((int)DieReason.ByMix);
        }

        // Unsupported stacks still place the replacement without a spreading pattern.
        if (puffCount <= 3)
            SpreadPuffs(factory, puffSeed, puffCount);
        factory.SetPlant(thePlantColumn, thePlantRow, (int)MixData.PlantType.ScaredyShroom, isFreeSet: true);
    }

    private void SpreadPuffs(CreatePlant factory, int puffSeed, int puffCount)
    {
        int forwardCount = puffCount == 3 ? 2 : 1;
        for (int count = 0; count < forwardCount; count++)
            factory.SetPlant(thePlantColumn + 1, thePlantRow, puffSeed);
        for (int count = 1; count < puffCount; count++)
        {
            factory.SetPlant(thePlantColumn, thePlantRow + 1, puffSeed);
            factory.SetPlant(thePlantColumn, thePlantRow - 1, puffSeed);
        }
    }
}
