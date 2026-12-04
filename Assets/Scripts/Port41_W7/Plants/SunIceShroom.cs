using System.Collections.Generic;
using UnityEngine;

public class SunIceShroom : Producer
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
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        if (thePlantProduceInterval <= 0f) thePlantProduceInterval = 18f;
        Invoke(nameof(AnimExplode), 0.75f);
    }

    protected override void ProduceSun()
    {
        base.ProduceSun();
        if (board == null) return;
        int sunCols = 0;
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z != null && z.theStatus != 1 && !z.isMindControlled)
            {
                if (CreateItem.Instance != null)
                    CreateItem.Instance.SetCoin(z.Column, z.theZombieRow, 0, 0, z.transform.position);
                sunCols++;
            }
        }
        if (sunCols > 0 && Board.Instance != null)
        {
            new BoardAction(Board.Instance).CreateFreeze(transform.position, 4.0f, true);
        }
    }

    public virtual void AnimExplode()
    {
        if (board == null) return;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 1800);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, thePlantRow);
        new BoardAction(board).CreateCherryExplode(transform.position, thePlantRow, damage: dmg);
        GameAPP.PlaySound(57, 0.5f, 1f);
        ScreenShake.TriggerShake(0.08f);
    }

    public override void ProducerUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        thePlantProduceCountDown -= Time.deltaTime;
        if (thePlantProduceCountDown <= 0f)
        {
            thePlantProduceCountDown = Random.Range(18f, 24f);
            ProduceSun();
        }
    }
}
