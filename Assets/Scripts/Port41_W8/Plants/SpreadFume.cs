using System.Collections.Generic;
using UnityEngine;

public class SpreadFume : Plant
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
        factory.SetPlant(thePlantColumn, thePlantRow, (int)MixData.PlantType.FumeShroom, isFreeSet: true);
    }

    private void SpreadPuffs(CreatePlant factory, int puffSeed, int puffCount)
    {
        for (int offset = 1; offset <= puffCount; offset++)
        {
            for (int count = 0; count < puffCount - offset + 1; count++)
                factory.SetPlant(thePlantColumn + offset, thePlantRow, puffSeed);
        }
    }
}
