using System.Collections.Generic;
using UnityEngine;

public class SuperPogoZombie : PogoZombie
{
    private float waitTime;
    private bool jumped;
    private float jumpX;
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt)
    {
        if (!isMindControlled && shadow != null && shadow.transform.position.x < jumpX && shadow.transform.position.x > 1.5f
            && waitTime < 5f && !jumped)
        {
            waitTime += dt;
            if (theStatus != 1 && theStatus != 0)
                theStatus = 19;
            if (TryGetComponent<Rigidbody2D>(out var rb))
                rb.velocity = Vector2.zero;
            if (waitTime >= 5f)
            {
                anim?.SetTrigger("jump");
                jumped = true;
                Vx = -4.25f;
                Vy = 6f;
            }
        }
        else if (board != null && shadow != null && !jumped && theStatus != 1 && theStatus != 0)
        {
            int lastCol = board.columnNum - 1;
            float maxX = board.SceneLayout?.WorldX(lastCol) ?? Lawnf.GetBoxXFromColumn(lastCol);
            if (shadow.transform.position.x >= maxX - 1f)
                theStatus = 14;
        }
        base.Tick(dt);
    }

    public virtual void BigJump()
    {
        if (GameAPP.theGameStatus != 0) return;
        if (theStatus != 1) theStatus = 20;
        if (shadow != null && shadow.TryGetComponent<Renderer>(out var sr)) sr.enabled = false;
    }
    protected virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null && Lawnf.ValueBetween(theFirstArmorHealth, 0f, Mathf.Max(1f, theFirstArmorMaxHealth) * 0.5f))
            Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public override void PositionUpdate()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        base.PositionUpdate();
        if (GameAPP.theGameStatus == 0 && theStatus != 1 && theStatus != 20)
            AdjustPosition();
    }



    protected override void Start()
    {
        base.Start();
        if (Lawnf.TravelDebuff(8)) theOriginSpeed *= 1.25f;
    }

    public new void LoseJumper()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        theOriginSpeed = 1f;
        AdjustPosition();
    }
}
