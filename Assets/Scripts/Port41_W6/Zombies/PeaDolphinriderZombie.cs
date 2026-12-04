using System.Collections.Generic;
using UnityEngine;

public class PeaDolphinriderZombie : SnowDolphinrider
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = 0.75f;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying || beforeDying) return;
        attributeCountDown -= dt;
        if (attributeCountDown <= 0f) AttributeEvent();
    }

    public virtual void AnimShoot()
    {
        if (theStatus == (int)ZombieStatus.Dying || theStatus == (int)ZombieStatus.Dolphinrider_jump
            || beforeDying || isChangingRow || CreateBullet.Instance == null)
            return;

        Transform muzzle = transform.Find("Shoot");
        if (muzzle == null) return;

        Vector3 origin = muzzle.position;
        int movement = (int)(isMindControlled ? BulletMoveWay.MoveRight : BulletMoveWay.Left);
        GameObject projectile = CreateBullet.Instance.SetBullet(origin.x, origin.y, theZombieRow, ShotType, movement);
        if (projectile == null || !projectile.TryGetComponent<Bullet>(out var bullet)) return;

        bullet.theBulletDamage = ShotDamage;
        bullet.isZombieBullet = !isMindControlled;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    public virtual void AttributeEvent()
    {
        if (theStatus == (int)ZombieStatus.Default || theStatus == (int)ZombieStatus.Dolphinrider_fast)
            anim?.SetTrigger("shoot");
        attributeCountDown = 0.75f;
    }

    protected virtual int ShotType => (int)CreateBullet.BulletType.Pea;
    protected virtual int ShotDamage => 20;

    public virtual void GetBulletType() { AnimShoot(); }
    public virtual void GetDamage() { AnimShoot(); }
}
