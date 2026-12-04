using System.Collections.Generic;
using UnityEngine;

public class BlackFootballZombie_c2 : BlackFootballZombie_b
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = 0.1f;
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying || beforeDying) return;
        attributeCountDown -= Time.deltaTime;
        if (attributeCountDown <= 0f) AttributeEvent();
    }

    public virtual void AnimShoot()
    {
        if (shoot == null || CreateBullet.Instance == null) return;
        Vector3 origin = shoot.position;
        origin.x += isMindControlled ? 0.4f : -0.4f;
        int movement = (int)(isMindControlled ? BulletMoveWay.MoveRight : BulletMoveWay.Left);
        GameObject projectile = CreateBullet.Instance.SetBullet(
            origin.x, origin.y, theZombieRow, (int)CreateBullet.BulletType.IronPea, movement);
        if (projectile == null || !projectile.TryGetComponent<Bullet>(out var bullet)) return;

        bullet.theBulletDamage = 80;
        bullet.isZombieBullet = !isMindControlled;
        bullet.theBulletType = 268;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    public override void AttributeEvent()
    {
        if (beforeDying) return;
        attributeCountDown = 0.1f / (Mathf.Clamp01(theSpeed) * 0.8f + 0.2f);
        anim?.SetTrigger("shoot");
    }

    public override void SetCold(float time) { }
    public override void SetFreeze(float time) { }
    public override void Buttered(float time = 4f, bool sprite = true) { }
    public override void KnockBack(float distance = 1f, int reason = 0) { }

    public override void PlayEatSound2()
    {
        GameAPP.PlaySound(8);
    }
}
