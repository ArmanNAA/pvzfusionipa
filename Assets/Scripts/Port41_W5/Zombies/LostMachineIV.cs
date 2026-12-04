using Cysharp.Threading.Tasks;
using UnityEngine;

public class LostMachineIV : LostMachine, IRedSignal
{
    public SpriteRenderer red;

    private bool isBroken;
    private int shotCount;

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = 1f;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (!CanShoot()) return;

        attributeCountDown -= dt;
        if (attributeCountDown <= 0f) AttributeEvent();
    }

    private bool CanShoot() => !isBroken && !beforeDying && theStatus != (int)ZombieStatus.Dying &&
        theHealth > 0f && GameAPP.theGameStatus == 0 && board != null && !IsAwaitingVisibleEntrance;

    public override void AnimShoot()
    {
        if (!CanShoot() || board != Board.Instance || CreateBullet.Instance == null) return;

        bool heavyShot = ++shotCount == 3;
        if (heavyShot) shotCount = 0;

        Vector3 origin = shoot != null ? shoot.position : transform.position;
        int type = heavyShot ? 256 : 101;
        int damage = heavyShot ? theAttackDamage * 2 : 20;
        if (GameAPP.bulletPrefab[type] == null) return;

        bool shootsRight = this.GetExtraState().towards == 1 || isMindControlled;
        var shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, theZombieRow, type, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return;

        bullet.isZombieBullet = !isMindControlled;
        if (shootsRight && bullet.isZombieBullet) shot.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        bullet.theBulletDamage = damage;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    public virtual void AttributeEvent()
    {
        if (!CanShoot()) return;

        attributeCountDown = 1.5f;
        if (anim != null) anim.SetTrigger("shoot");
        else AnimShoot();
    }

    public virtual async void OnBreakDown()
    {
        if (isBroken || beforeDying || theHealth <= 0f || theStatus == (int)ZombieStatus.Dying ||
            GameAPP.theGameStatus != 0)
            return;

        isBroken = true;
        ChangeStatus((int)ZombieStatus.Default);
        GameAPP.PlaySound(64, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(95, Position + Vector2.up, theZombieRow);
        if (red != null) red.enabled = false;
        anim?.CrossFade("idle", 0.2f);

        var token = this.GetCancellationTokenOnDestroy();
        if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow()) return;
        ParticleManager.Instance?.SetParticle(165, Position + Vector2.up * 1.5f, theZombieRow);
        if (await UniTask.Delay(4000, cancellationToken: token).SuppressCancellationThrow()) return;
        if (!beforeDying && theHealth > 0f && theStatus != (int)ZombieStatus.Dying)
            anim?.CrossFade("walk", 0.2f);
    }

    public override void PlayEatSound2()
    {
        GameAPP.PlaySound(8);
    }

    public virtual void BreakDown(int column, int row)
    {
        OnBreakDown();
    }
}
