using System.Collections.Generic;
using UnityEngine;

public class SuperMachineNutZombie : MachineNutZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public override void InitType() { }

    protected override void Start()
    {
        base.Start();
        InitType();
    }

    protected override void DieEvent()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        GameAPP.PlaySound(43, 0.5f, 1f);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, theZombieRow);
    }
}
