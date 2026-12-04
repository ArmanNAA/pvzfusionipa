using System.Collections.Generic;
using UnityEngine;

public class JackboxJumpZombie : SuperPogoZombie
{
    protected float _portActionTimer = 2.5f;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        _portActionTimer -= dt;
        if (_portActionTimer <= 0f && transform.position.x < 5.5f && transform.position.x > -7f)
        {
            _portActionTimer = 99f;
            AnimPop();
        }
    }

    public virtual void AnimJumpEnd()
    {
        if (GameAPP.theGameStatus != 0) return;
    }
    public virtual void AnimJumpStart()
    {
        if (GameAPP.theGameStatus != 0) return;
    }
    public virtual void AnimPop()
    {
        if (Board.Instance != null && Board.Instance.plantArray != null)
        {
            var plist = new List<GameObject>(Board.Instance.plantArray);
            foreach (var pGo in plist)
            {
                if (pGo != null && pGo.TryGetComponent<Plant>(out var p) && Vector2.Distance(p.transform.position, transform.position) <= 1.8f)
                    p.TakeDamage(300);
            }
        }
        GameAPP.PlaySound(40);
    }
    public override void BigJump()
    {
        if (GameAPP.theGameStatus != 0) return;
    }
    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }

    protected override void DieEvent()
    {
        if (Lawnf.TravelDebuff(8)) Lawnf.ZombieExplode(transform.position, 2.5f, 900, true, false);
        if (CreateZombie.Instance != null && Board.Instance != null)
            CreateZombie.Instance.SpawnCombatZombie(theZombieRow, 30, transform.position.x, isMindControlled);
    }
}
