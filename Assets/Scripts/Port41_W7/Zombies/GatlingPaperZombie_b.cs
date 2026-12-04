using UnityEngine;

public class GatlingPaperZombie_b : GatlingPaperZombie_a
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = 1.5f;
    }

    public override void AnimShoot()
    {
        if (GameAPP.theGameStatus != 0 || CreateBullet.Instance == null || board == null ||
            theStatus == (int)ZombieStatus.Dying || beforeDying || isChangingRow || theHealth <= 0f)
            return;

        var muzzle = Port41BulletHelper.FindChildRecursive(transform, "Shoot");
        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, muzzle, new Vector3(-0.5f, 0.4f, 0f));
        var spawned = CreateBullet.Instance.SetBullet(position.x, position.y, theZombieRow,
            (int)CreateBullet.BulletType.SuperCherry, 0);
        if (spawned == null || !spawned.TryGetComponent<Bullet>(out var bullet)) return;
        bullet.isZombieBullet = !isMindControlled;
        bullet.Damage = 1000;
        GameAPP.PlaySound(UnityEngine.Random.Range(3, 5), 0.5f, 1f);
    }

    public override void AttributeEvent()
    {
        if (theStatus != (int)ZombieStatus.Paper_losePaper) anim?.SetTrigger("shoot");
        attributeCountDown = theStatus == (int)ZombieStatus.Paper_angry ? 0.5f : 1.5f;
    }
}
