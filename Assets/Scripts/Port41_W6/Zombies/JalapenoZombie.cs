using System.Collections.Generic;
using UnityEngine;

public class JalapenoZombie : Zombie
{
    protected float _portActionTimer = 2.5f;

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = Random.Range(13.22f, 22.68f);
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
}
