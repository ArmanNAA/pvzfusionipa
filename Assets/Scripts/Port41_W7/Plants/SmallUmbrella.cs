using System.Collections.Generic;
using UnityEngine;

public class SmallUmbrella : Plant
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
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        UpdateAttackCountDown();
    }

    public virtual void AnimBlock()
    {
        if (board != null && GameAPP.theGameStatus == 0)
        {
            var target = Lawnf.GetNearestZombie(transform.position, thePlantRow, 1.0f);
            if (target != null) target.TakeDamage(0, 106);
        }
        GameAPP.PlaySound(50);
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

    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<Zombie>(out var z) && z.theZombieRow == thePlantRow && Lawnf.InLandStatus(z))
        {
            if (thePlantAttackCountDown <= 0f)
            {
                thePlantAttackCountDown = 0.5f;
                z.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 40));
            }
        }
    }
}
