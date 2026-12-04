using System.Collections.Generic;
using UnityEngine;

public class NutUmbrella : CornUmbrella
{
    protected float _portAuraTimer;

    protected override void Awake()
    {
        base.Awake();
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
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (_portAuraTimer > 0f) _portAuraTimer -= Time.deltaTime;
        if (_portAuraTimer <= 0f)
        {
            _portAuraTimer = 0.5f;
        }
    }

    protected override void BlockEffect(Zombie zombie)
    {
        base.BlockEffect(zombie);
        Recover(40);
        var pot = GetUmbrellaPot();
        if (pot != null) pot.Recover(25);
    }

    protected virtual void ReplaceSprite()
    {
        float ratio = (float)thePlantHealth / Mathf.Max(1, thePlantMaxHealth);
        foreach (Transform child in transform)
        {
            if (child == null) continue;
            if (child.name.Contains("1") || child.name.Contains("cracked1"))
                child.gameObject.SetActive(ratio <= 0.66f);
            else if (child.name.Contains("2") || child.name.Contains("cracked2"))
                child.gameObject.SetActive(ratio <= 0.33f);
        }
    }
}
