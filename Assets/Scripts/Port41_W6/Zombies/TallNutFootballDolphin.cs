using System.Collections.Generic;
using UnityEngine;

public class TallNutFootballDolphin : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public override void Buttered(float time = 4f, bool sprite = true)
    {
        theButterCountDown = 0f;
    }
    public virtual void CanAttack()
    {
        if (theStatus == 1 || board == null) return;
        if (anim != null && isAttacking) anim.SetBool("isAttacking", true);
    }
    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public override void KnockBack(float distance = 1f, int reason = 0)
    {
        AdjustPosition();
    }
    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<Plant>(out var p) && p.thePlantRow == theZombieRow)
            EffectManager.SetEffect(p, 1f, 1f);
        base.OnTriggerStay2D(collision);
    }

    protected override void OnFixedUpdate()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        base.OnFixedUpdate();
        if (GameAPP.theGameStatus == 0 && theStatus != 1) AdjustPosition();
    }
}
