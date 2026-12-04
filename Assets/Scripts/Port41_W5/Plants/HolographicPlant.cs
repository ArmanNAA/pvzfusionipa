using System.Collections.Generic;
using UnityEngine;

public class HolographicPlant : Plant
{
    public MixData.PlantType HolographicType { get; set; } = (MixData.PlantType)(-1);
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
        if ((int)HolographicType >= 0 && CreatePlant.Instance != null && board != null)
        {
            CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, (int)HolographicType);
        }
    }

    public override void Crashed()
    {
        if (TravelRoguePlant.HasCrushProtection(this)) return;
        FlashOnce();
        Die();
    }
}
