using System.Collections.Generic;
using UnityEngine;

public class CactusNut : WallNut
{
    public List<GameObject> changeSprites;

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

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!this.IsPlantActive() || board == null || GameAPP.theGameStatus != 0) return;
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, 2.2f))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && z.theZombieRow == thePlantRow && Lawnf.InLandStatus(z))
            {
                z.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 20));
                break;
            }
        }
    }

    protected override void ReplaceSprite()
    {
        float ratio = (float)thePlantHealth / Mathf.Max(1, thePlantMaxHealth);
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child == null) continue;
            if (child.name.Contains("1")) child.gameObject.SetActive(ratio <= 0.66f);
            else if (child.name.Contains("2")) child.gameObject.SetActive(ratio <= 0.33f);
        }
    }
}
