using System.Collections.Generic;
using UnityEngine;

public class WaterBamboo : Bamboo
{
    public GameObject ice;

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
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
    }

    protected override void CrashWithZombie(Zombie zombie, float multiplier)
    {
        if (this.GetAttributeCount() > 0)
        {
            this.AddAttributeCount(-1);
            UpdateText();
            multiplier = 3f;
        }
        else if (zombie.HasBuff(EffectType.Freeze)) multiplier = 2f;
        base.CrashWithZombie(zombie, multiplier);
    }

    public override void InfluenceByIceShroom()
    {
        this.AddAttributeCount(14);
        TryBeDisable(1f);
        UpdateText();
    }
    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
    public override void UpdateText()
    {
        base.UpdateText();
        if (ice != null) ice.SetActive(this.GetAttributeCount() > 0);
    }
}
