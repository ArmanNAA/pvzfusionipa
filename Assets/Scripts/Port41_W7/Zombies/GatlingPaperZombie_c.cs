using UnityEngine;
using UnityEngine.Rendering;

public class GatlingPaperZombie_c : GatlingPaperZombie_b
{
    public SortingGroup gun;
    public Transform shoot_gun;

    public virtual void AnimShootGun()
    {
        if (shoot_gun == null || GameAPP.theGameStatus != 0 || CreateBullet.Instance == null || board == null ||
            theStatus == (int)ZombieStatus.Dying || beforeDying || isChangingRow || theHealth <= 0f)
            return;

        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, shoot_gun, new Vector3(-0.5f, 0.4f, 0f));
        var spawned = CreateBullet.Instance.SetBullet(position.x, position.y, theZombieRow,
            (int)CreateBullet.BulletType.SuperCherry, 0);
        if (spawned == null || !spawned.TryGetComponent<Bullet>(out var bullet)) return;
        bullet.isZombieBullet = !isMindControlled;
        bullet.Damage = 1800;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    public override void AttributeEvent()
    {
        base.AttributeEvent();
        if (theStatus == (int)ZombieStatus.Paper_angry) anim?.SetTrigger("shoot2");
    }

    public virtual void TakeGun()
    {
        if (gun != null) gun.sortingOrder = 25;
    }
}
