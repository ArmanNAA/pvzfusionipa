using System.Collections.Generic;
using UnityEngine;

public class BigCoinShroom : Producer
{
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
        if (thePlantProduceInterval <= 0f) thePlantProduceInterval = 50f;
    }

    protected override void ProduceSun()
    {
        if (board == null || !this.IsPlantActive() || CreateItem.Instance == null) return;

        GameAPP.PlaySound(97, 0.5f, 1f);
        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        for (int i = 0; i < 3; i++)
        {
            CreateItem.Instance.SetCoin(thePlantColumn, thePlantRow,
                (int)ItemType.GoldCoin, 0, position, freeSet: true);
        }
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
    public virtual bool SuperSkill()
    {
        if (!this.IsPlantActive() || board == null) return false;
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(69, transform.position, thePlantRow);
        GameAPP.PlaySound(66, 0.5f, 1f);
        foreach (var z in Lawnf.GetZombiesByRow(thePlantRow))
            if (z != null && Lawnf.InLandStatus(z)) z.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 900));
        return true;
    }
}
