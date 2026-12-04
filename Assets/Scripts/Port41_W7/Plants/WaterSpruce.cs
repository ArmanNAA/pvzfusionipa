using System.Collections.Generic;
using UnityEngine;

public class WaterSpruce : SpruceShooter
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
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override GameObject FireShot()
    {
        bool iceShot = this.GetAttributeCount() > 0;
        GameObject shot = FireSpruceBolt(iceShot ? 135 : 134);
        if (shot != null && iceShot)
        {
            this.AddAttributeCount(-1);
            UpdateText();
        }

        return shot;
    }

    public virtual void Grab()
    {
        var tz = Lawnf.GetNearestZombie(transform.position, -1, 3f);
        if (tz != null) tz.TakeDamage(0, 80);
    }
    public override void InfluenceByIceShroom()
    {
        this.AddAttributeCount(14);
        UpdateText();
    }
    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
    public override void Shoot1() => AnimShoot();

    public override void UpdateText()
    {
        base.UpdateText();
        if (ice != null) ice.SetActive(this.GetAttributeCount() > 0);
    }
}
