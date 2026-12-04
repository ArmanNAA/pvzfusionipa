using System.Collections.Generic;
using UnityEngine;

public class SuperPenguinZombie : PenguinZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public override void AnimCrash()
    {
        GameAPP.PlaySound(8);
    }

    protected override void Start()
    {
        base.Start();
        var snow = SnowMap.Instance;
        if (snow == null || snow.Board != board || board != Board.Instance) return;

        anim?.Play("skating");
        theStatus = (int)ZombieStatus.Raised;
        SnowMap.QuickSnow();
    }
}
