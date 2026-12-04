using System.Collections.Generic;
using UnityEngine;

public class GatlingBlackFootball : GatlingFootballZombie
{
    public override void AnimShoot()
    {
        int shotType = Lawnf.TravelDebuff(37) && !isMindControlled ? 229 : (int)CreateBullet.BulletType.IronPea;
        Bullet bullet = FireShot(shotType, 80);
        if (bullet != null) bullet.theBulletType = 268;
    }

    public virtual void CanAttack()
    {
        if (Lawnf.TravelDebuff(36))
        {
            theAttackTarget = null;
            isAttacking = false;
        }
        anim?.SetBool("isAttacking", isAttacking);
    }
    public override bool CanAttack(IDamageable target) => !Lawnf.TravelDebuff(36) && base.CanAttack(target);

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (!Lawnf.TravelDebuff(36))
        {
            base.OnTriggerStay2D(collision);
            return;
        }
        if (isAttacking || theAttackTarget != null) CanAttack();
    }

    public override void KnockBack(float distance = 1f, int reason = 0) { }
}
