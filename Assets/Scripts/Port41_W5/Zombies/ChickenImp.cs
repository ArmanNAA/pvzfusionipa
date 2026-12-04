using System.Collections.Generic;
using UnityEngine;

public class ChickenImp : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    protected override void BodyTakeDamage(int damage)
    {
        theHealth -= damage;
    }

    public override void Die(int reason = 0)
    {
        base.Die(reason == 1 ? 1 : 2);
    }

    protected override void DieEvent()
    {
        if (CreateZombie.Instance != null && Board.Instance != null)
            CreateZombie.Instance.SpawnCombatZombie(theZombieRow, 37, transform.position.x, isMindControlled);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position + Vector3.up * 0.5f, theZombieRow);
    }
}
