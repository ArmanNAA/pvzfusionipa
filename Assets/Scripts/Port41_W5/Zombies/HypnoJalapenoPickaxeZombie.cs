using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class HypnoJalapenoPickaxeZombie : Pickaxe_b
{
    protected float _portActionTimer = 2.5f;

    protected override void Awake()
    {
        base.Awake();
        theStatus = 12;
        this.GetExtraState().digSpeed = 10f;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        _portActionTimer -= dt;
        if (_portActionTimer <= 0f && theFreezeCountDown <= 0f)
        {
            _portActionTimer = 3.2f;
            AnimShoot();
        }
    }

    public virtual void AnimShoot()
    {
        if (CreateBullet.Instance != null && Board.Instance != null)
        {
            var bGo = CreateBullet.Instance.SetBullet(transform.position.x - 0.5f, transform.position.y + 0.4f, theZombieRow, 0, 0);
            if (bGo != null && bGo.TryGetComponent<Bullet>(out var b)) { b.isZombieBullet = true; b.theBulletDamage = Mathf.Max(20, theAttackDamage); }
        }
    }
    public virtual void AttributeEvent()
    {
        new BoardAction(board).CreateFireLine(theZombieRow, 1800);
    }
    public virtual void ChangeStatus()
    {
        if (GameAPP.theGameStatus != 0) return;
    }
    public virtual void PlayEatSound2() { PlayEatSound(); }
    protected virtual void RiseUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        transform.rotation = Quaternion.Euler(0f, isMindControlled ? 180f : 0f, 0f);
        AdjustPosition();
    }
    protected override void ZombieUpdate(float dt)
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        if (board != null && Random.Range(0, 100) < 1)
            new BoardAction(board).CreateFireLine(theZombieRow, 300, !isMindControlled);
    }
}
