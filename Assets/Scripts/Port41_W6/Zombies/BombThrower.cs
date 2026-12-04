using System.Collections.Generic;
using UnityEngine;

public class BombThrower : KirovAirship
{
    public GameObject patels1;
    public GameObject patels2;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void PlayMachineSound() { GameAPP.PlaySound(83, 0.5f, 1f); }


    public override void CreateBomb()
    {
        DropBomb("zombies/intravel/superkirov/superbomb/SuperBomb", "Superbomb_1");
    }
}
