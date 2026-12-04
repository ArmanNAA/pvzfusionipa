using System.Collections.Generic;
using UnityEngine;

public class SnowCrab : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void CanAttack()
    {
        var a = anim; if (a != null) a.SetBool("isAttacking", false); // 4.1 non-biting guard
    }

    public override bool CanAttack(IDamageable target) => false;

    protected override void OnTriggerStay2D(Collider2D collision) { }

    public override void SetCold(float time) { }

    public override void SetFreeze(float time) { }
}
