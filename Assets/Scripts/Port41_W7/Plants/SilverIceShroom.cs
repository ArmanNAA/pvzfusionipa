using System.Collections.Generic;
using UnityEngine;

public class SilverIceShroom : IceShroom
{
    private float silverFreezeCountdown = 1.5f;
    private bool silverFreezeTriggered;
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
    }

    protected override void Update()
    {
        if (silverFreezeTriggered || GameAPP.theGameStatus != 0) return;
        if (board != null && thePlantHealth > 0)
        {
            silverFreezeCountdown -= Time.deltaTime;
            if (silverFreezeCountdown < 0f)
            {
                Explode();
                return;
            }
        }
        base.Update();
    }

    public virtual void AnimExplode() => Explode();

    public virtual void Explode()
    {
        if (silverFreezeTriggered || board == null) return;
        silverFreezeTriggered = true;
        Vector2 position = shadow != null ? shadow.transform.position : transform.position;
        new BoardAction(board).CreateFreeze(position, 5f);
        Die();
    }

    public override void Crashed()
    {
        if (isCrashed || TravelRoguePlant.HasCrushProtection(this)) return;
        isCrashed = true;
        Explode();
    }
}
