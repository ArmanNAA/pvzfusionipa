using System.Collections.Generic;
using UnityEngine;

public class NutPumpkin : Pumpkin
{
    public GameObject nut;

    protected override void Awake()
    {
        base.Awake();
        isPumpkin = true;
        isNut = true;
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
        if (!this.IsPlantActive() || board == null || GameAPP.theGameStatus != 0) return;
        if (nut != null)
        {
            float targetScale = 1.0f;
            Vector3 s = nut.transform.localScale;
            float next = Mathf.MoveTowards(s.x, targetScale, Time.deltaTime * 0.02f);
            if (next != s.x)
                nut.transform.localScale = new Vector3(next, next, s.z);
        }
    }
}
