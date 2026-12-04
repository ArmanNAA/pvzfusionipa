using System.Collections.Generic;
using UnityEngine;

public class DoomPlantern : IcePlantern
{
    private float _portAuraTimer;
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
        EvolutionFogSystem.RegisterLightPlant(this, 1);
        this.SetAttributeCountdown(3f);
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;
        if (_portAuraTimer > 0f) _portAuraTimer -= Time.deltaTime;
        if (_portAuraTimer <= 0f)
        {
            _portAuraTimer = 0.5f;
            EvolutionFogSystem.RegisterLightPlant(this, 1);
        }
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;

        const float chargeInterval = 3f;
        this.SetAttributeCountdown(chargeInterval);
        foreach (Plant plant in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
            if (plant is DoomTorch torch && torch.board == board)
                torch.Charge(chargeInterval);
    }

    public virtual void ChargeByLight() => AttributeEvent();

}
