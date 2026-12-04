using System.Collections.Generic;
using UnityEngine;

public class ZombieEndoFlame : Plant
{
    public GameObject zombieFertilize;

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
        if (anim != null) anim.Play("enter");
        CreateParticle.SetParticle(9, transform.position, Mathf.Clamp(thePlantRow, 0, 5), true);
        GameAPP.PlaySound(48, 0.5f, 1.0f);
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
    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, thePlantRow);
        GameAPP.PlaySound(57, 0.5f, 1f);
        if (board != null) new BoardAction(board).CreateCherryExplode(transform.position, thePlantRow, damage: 900);
    }
    public virtual void GetShield()
    {
        Recover(25);
        thePlantAttackCountDown = Mathf.Max(0f, thePlantAttackCountDown);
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
}
