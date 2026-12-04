using UnityEngine;

public class SunJalapeno : Jalapeno
{

    public override void AnimExplode()
    {
        if (board == null || detonated) return;
        detonated = true;
        var field = board;
        int damage = attackDamage;
        Die();
        var plants = Lawnf.GetAllPlants(field).FindAll(plant => plant != null && plant != this && plant.thePlantRow == thePlantRow);
        field.boardAction.CreateFireLine(thePlantRow, damage + plants.Count * 500, fromType: thePlantType,
            action: zombie => CreateCoin.Instance?.SetCoin(0, 0, 0, 0, (Vector3)zombie.Position + Vector3.up * .5f));
        foreach (var plant in plants)
        {
            bool survive = Random.Range(0, 3) == 0 && plant.thePlantHealth < damage;
            plant.TakeDamage(survive ? Mathf.Max(0, plant.thePlantHealth - 1) : damage);
            plant.FlashOnce();
            CreateCoin.Instance?.SetCoin(plant.thePlantColumn, plant.thePlantRow, 1, 0);
        }
    }

    public override void Crashed()
    {
        if (!TravelRoguePlant.HasCrushProtection(this)) AnimExplode();
    }
}
