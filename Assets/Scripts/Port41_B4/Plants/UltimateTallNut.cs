using System.Collections.Generic;
using UnityEngine;

public class UltimateTallNut : TallNutFootball
{
    protected override void Awake()
    {
        base.Awake();
        isNut = true;
    }

    protected override void ReplaceSprite()
    {
        if (transform.childCount < 3) return;
        base.ReplaceSprite();
    }

    public override void TakeDamage(int damage)
    {
        if (damage <= 0)
        {
            base.TakeDamage(damage);
            return;
        }
        if (Timers[(int)PlantTimer.IronCurtain] > 0f) return;

        var allies = GetUltimateTallNuts();
        int share = Mathf.Min(damage, 200) / allies.Count;
        if (Lawnf.TravelAdvanced(AdvBuff.我是传奇))
        {
            foreach (var plant in Lawnf.GetAllPlants(board))
            {
                if (plant.thePlantType != (int)MixData.PlantType.UltimateChomper
                    && plant.thePlantType != (int)MixData.PlantType.GarlicUltimateChomper) continue;
                share /= 10;
                break;
            }
        }

        share = Mathf.Max(1, share);
        foreach (var ally in allies)
            ally.TakeSharedTallNutDamage(share);
    }

    public override void TakeDamage(int damage, int damageType)
    {
        if (damageType == (int)DamageType.UltimateTallNutAll)
            base.TakeDamage(Mathf.Min(damage, 200));
        else
            TakeDamage(damage);
    }

    public override void AttributeEvent()
    {
        Recover(500);
    }

    public override void Crashed()
    {
        if (TravelRoguePlant.HasCrushProtection(this) || Lawnf.TravelAdvanced(0x2EF8)) return;
        base.Crashed();
    }

    public List<Plant> GetUltimateTallNuts()
    {
        var list = new List<Plant>();
        if (board != null)
        {
            foreach (var plant in Lawnf.GetAllPlants(board))
                if (plant.thePlantHealth > 0 && (MixData.PlantType)plant.thePlantType is
                    MixData.PlantType.UltimateTallNut or MixData.PlantType.UltimatePotatoNut)
                    list.Add(plant);
        }
        if (list.Count == 0) list.Add(this);
        return list;
    }
}
