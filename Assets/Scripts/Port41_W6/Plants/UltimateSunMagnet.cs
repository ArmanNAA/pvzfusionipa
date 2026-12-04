using System.Collections.Generic;
using UnityEngine;
using System.Collections;

public class UltimateSunMagnet : SunMagnetShroom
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
        if (thePlantProduceInterval <= 0f) thePlantProduceInterval = 18f;
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;
        float spd = Mathf.Min(4.0f, 1.0f + Mathf.Max(0, this.GetLightLevel()) * 0.15f);
        this.GetExtraState().attributeSpeed = spd;
    }

    protected override void ProduceSun()
    {
        base.ProduceSun();
        base.ProduceSunWithNoSound();
    }

    public override void AnimProduce()
    {
        base.AnimProduce();
        if (gameObject.activeInHierarchy) StartCoroutine(SunRepair());
    }
    public override void AttributeEvent()
    {
        Recover(Mathf.Max(20, thePlantMaxHealth / 20));
    }
    public virtual IEnumerator SunRepair()
    {
        yield return new WaitForSeconds(0.1f);
        int heal = Mathf.Max(50, 50 + Mathf.Max(0, this.GetLightLevel()) * 25);
        foreach (var p in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (p != null && p.thePlantHealth > 0 && p.thePlantHealth < p.thePlantMaxHealth)
            {
                p.Recover(heal);
            }
        }
    }
}
