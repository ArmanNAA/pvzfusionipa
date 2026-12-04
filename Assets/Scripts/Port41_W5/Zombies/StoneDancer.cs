using System.Collections.Generic;
using UnityEngine;

public class StoneDancer : MoneyZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void AttributeEvent()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        if (CreateZombie.Instance != null && Board.Instance != null)
        CreateZombie.Instance.SpawnCombatZombie(theZombieRow, 64, transform.position.x - 0.5f, isMindControlled);
    }

    protected override void DieEvent()
    {
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, theZombieRow);
    }
}
