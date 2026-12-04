using System.Collections.Generic;
using UnityEngine;

public class IcePot : Pot
{
    private float coolTimer;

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
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
    }

    protected override void Update()
    {
        base.Update();
        if (!this.IsPlantActive() || board == null || board.createPlant == null || GameAPP.theGameStatus != 0)
            return;

        var grid = board.EnsureGridSystem()?.GetGrid(thePlantColumn, thePlantRow);
        if (grid == null) return;
        foreach (Plant plant in grid.plants)
        {
            if (plant == null || plant.board != board || plant.thePlantHealth <= 0) continue;
            var replacement = (MixData.PlantType)plant.thePlantType switch
            {
                MixData.PlantType.TorchFireNut => MixData.PlantType.WallNut,
                MixData.PlantType.TorchFirePumpkin => MixData.PlantType.Pumpkin,
                MixData.PlantType.FireSquash => MixData.PlantType.Squash,
                MixData.PlantType.FireMine => MixData.PlantType.PotatoMine,
                _ => (MixData.PlantType)(-1)
            };
            if ((int)replacement < 0) continue;

            coolTimer += Time.deltaTime;
            if (coolTimer <= 10f) return;

            float armingTime = plant.attributeCountdown;
            GameObject placed = board.createPlant.SetPlant(plant.thePlantColumn, plant.thePlantRow,
                (int)replacement, isFreeSet: true, allowSpecialSeed: true);
            if (placed != null && placed.TryGetComponent<Plant>(out var newPlant))
            {
                if (replacement == MixData.PlantType.PotatoMine)
                    newPlant.attributeCountdown = Mathf.Min(armingTime, 0.5f);
                coolTimer = 0f;
                plant.Die((int)DieReason.ByMix);
            }
            return;
        }
    }
}
