using System.Collections.Generic;
using UnityEngine;

public class SuperCaltropPot : Pot
{
    private float timer = 4f;

    public GameObject butterPrefab;

    protected override void Awake()
    {
        base.Awake();
        isPot = true;
        isShort = true;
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
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer = Lawnf.TravelAdvanced(22) ? 2.5f : 5.0f;
            var host = Lawnf.Get1x1Plants(thePlantColumn, thePlantRow);
            if (host != null && host.Count > 0)
            {
                var nz = Lawnf.GetNearestZombie(transform.position, thePlantRow, 2.5f);
                if (nz != null)
                {
                    nz.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 160));
                    nz.SetFreeze(2f);
                }
            }
        }
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        Lawnf.SetDroppedCard(transform.position, 0);
    }
}
