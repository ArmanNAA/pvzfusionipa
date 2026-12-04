using System.Collections.Generic;
using UnityEngine;

public class PuffPumpkin : Pumpkin
{
    public GameObject head1;
    public GameObject head2;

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
        shieldHealth = thePlantHealth / 4;
        base.Start();
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        attributeCountdown = 8f;
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, thePlantRow);
        foreach (var p in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (p != null && p.thePlantHealth < p.thePlantMaxHealth) p.Recover(40);
        }
    }
    public virtual int GetDamage(int damage)
    {
        var crack = Lawnf.GetCrackStatus(thePlantHealth, Mathf.Max(1, thePlantMaxHealth));
        if (crack == CrackStatus.Good && damage > 1)
            return Mathf.Max(1, Mathf.RoundToInt(damage * 0.75f));
        return Mathf.Max(0, damage);
    }

    public override void TakeDamage(int damage)
    {
        base.TakeDamage(GetDamage(damage));
    }

    public virtual void GetDamage()
    {
        GetDamage(0);
    }

    public virtual void Instead()
    {
        if (thePlantHealth > 0) Recover(Mathf.Max(50, thePlantMaxHealth / 4));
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
