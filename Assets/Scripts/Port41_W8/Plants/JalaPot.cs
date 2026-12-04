using System.Collections;
using UnityEngine;

public class JalaPot : CherryPot
{
    private float jalaCD;

    protected override void OnUpdate()
    {
        base.OnUpdate();
        jalaCD = Mathf.Max(0f, jalaCD - Time.deltaTime);
    }

    public override void InfluenceByJalapeno()
    {
        if (board == null || jalaCD > 0f) return;
        jalaCD = .2f;
        var descendants = PlantMixTreeManager.GetTree((MixData.PlantType)16);
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (plant is not Shooter || plant.isFly || TypeMgr.FlyingPlants(plant.thePlantType)
                || descendants?.CanMixInto((MixData.PlantType)plant.thePlantType) != true) continue;
            plant.Recover(20);
            plant.ModifyTempDamage((PlantDamageAdder)74, 0.5f, 5f, false);
        }
    }

    internal static IEnumerator TemporarySpeed(Plant plant, float bonus, float seconds)
    {
        float previous = plant.thePlantSpeed;
        plant.AddSpeed(bonus);
        float delta = plant.thePlantSpeed - previous;
        yield return new WaitForSeconds(seconds);
        if (plant != null) plant.AddSpeed(-delta);
    }
}
