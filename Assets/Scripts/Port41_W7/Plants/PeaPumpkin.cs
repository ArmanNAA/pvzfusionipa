using System.Collections.Generic;
using UnityEngine;

public class PeaPumpkin : Pumpkin
{
    internal static readonly Dictionary<int, int> PeaPlant = new Dictionary<int, int>
    {
        { 0, 1 }, { 1030, 2 }, { 1090, 3 }, { 1032, 4 }, { 1168, 6 },
        { 1471, 6 }, { 1412, 1 }, { 1319, 1 }, { 1320, 2 }, { 1321, 3 },
        { 1322, 4 }, { 1385, 1 }, { 1386, 2 }, { 1387, 3 }, { 1388, 4 },
        { 1001, 1 }, { 1008, 2 }, { 1108, 3 }, { 1017, 4 }, { 1005, 1 },
        { 901, 4 }, { 301, 6 }, { 1331, 6 }, { 1034, 1 }, { 1105, 2 },
        { 1107, 3 }, { 1106, 4 }, { 1165, 6 }, { 1267, 1 }, { 1268, 2 },
        { 1269, 3 }, { 1270, 4 }, { 1292, 6 }, { 1194, 1 }, { 907, 4 },
        { 971, 4 }, { 1020, 1 }, { 1208, 1 }, { 1306, 4 }, { 985, 6 },
        { 1443, 1 }, { 5001, 1 }
    };

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(1.5f);
    }

    public override void AttributeEvent()
    {
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (plant is not Shooter || !PeaPlant.TryGetValue(plant.thePlantType, out var count)) continue;
            this.SetAttributeCount(count);
            anim.SetTrigger("shoot");
            this.SetAttributeCountdown(plant.thePlantAttackInterval * 2f);
            break;
        }
        if (attributeCountdown < 3f) this.SetAttributeCountdown(3f);
    }

    public void AnimShoot()
    {
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (plant is not Shooter shooter || !PeaPlant.ContainsKey(plant.thePlantType)) continue;
            var bullet = shooter.PublicShoot1();
            if (bullet != null)
            {
                var muzzle = transform.Find("Shoot");
                if (muzzle != null) bullet.transform.position = muzzle.position;
            }
        }
        if (this.GetAttributeCount() > 0)
        {
            this.AddAttributeCount(-1);
            anim.SetTrigger("shoot");
        }
    }
}
