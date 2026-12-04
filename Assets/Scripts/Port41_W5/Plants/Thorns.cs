using System.Collections.Generic;
using UnityEngine;

public class Thorns : Plant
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
        if (attributeCountdown <= 0f) attributeCountdown = 5f;
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    public virtual void AnimExplode()
    {
        if (board == null) return;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 1800);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(85, transform.position, thePlantRow);
        new BoardAction(board).CreateCherryExplode(transform.position, thePlantRow, damage: dmg);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        ScreenShake.TriggerShake(0.08f);
    }
    public override bool OnCrash()
    {
        AnimExplode();
        return true;
    }
}
