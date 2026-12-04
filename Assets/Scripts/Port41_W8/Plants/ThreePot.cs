using System.Collections.Generic;
using UnityEngine;

public class ThreePot : Pot
{
    private readonly HashSet<Plant> boosted = new HashSet<Plant>();
    private float timer;

    protected override void Start()
    {
        base.Start();
        EventManager.AddListener_obj(GameEvent.OnPlantShoot, OnPlantShoot, this);
    }

    private void OnPlantShoot(object source)
    {
        if (source is not Shooter shooter || shooter.board != board || shooter.thePlantColumn != thePlantColumn
            || shooter.thePlantRow != thePlantRow || !PeaPumpkin.PeaPlant.ContainsKey(shooter.thePlantType)) return;
        this.AddAttributeCount(1);
        if (this.GetAttributeCount() < 6) return;
        this.SetAttributeCount(0);
        for (int offset = -1; offset <= 1; offset += 2)
        {
            var shot = shooter.PublicShoot1();
            if (shot == null) continue;
            int row = Mathf.Clamp(shot.theBulletRow + offset, 0, board.roadNum - 1);
            shot.theMovingWay = row == shot.theBulletRow ? 0 : offset < 0 ? 4 : 5;
            shot.theBulletRow = row;
            shot.Damage = Mathf.Max(1, shot.Damage / 2);
        }
    }

    protected override void OnFixedUpdate()
    {
        timer -= Time.fixedDeltaTime;
        if (timer > 0f) return;
        timer = .5f;
        ClearBonuses();
        var family = PlantMixTreeManager.GetAllMixablePlantsCombined(MixData.PlantType.ThreePeater);
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (!family.Contains((MixData.PlantType)plant.thePlantType)) continue;
            boosted.Add(plant);
            plant.ModifyDamage((PlantDamageAdder)56, .2f);
        }
    }

    private void ClearBonuses()
    {
        foreach (var plant in boosted) if (plant != null) plant.ModifyDamage((PlantDamageAdder)56, 0f);
        boosted.Clear();
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveOwner(this);
        ClearBonuses();
        base.DieEventMustExecute(reason);
    }
}
