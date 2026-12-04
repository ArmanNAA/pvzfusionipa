using System.Collections.Generic;
using UnityEngine;

public class PuffSquash : Plant
{
    private enum Status { Idle = 0, Jumping = 1, Crashing = 2 }

    private Status status;
    private bool back;
    private readonly float speed = 3.5f;
    private Vector3 jumpTargetPosition;
    private float timer;
    private Collider2D disabledJumpCollider;

    public Collider2D col;

    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        NextStatus();
        PositionUpdate();
    }

    public virtual void AnimCrash()
    {
        RestoreJumpCollider();
        if (board != null && GameAPP.theGameStatus == 0)
        {
            var target = Lawnf.GetNearestZombie(transform.position, thePlantRow, 0.5f);
            if (target != null) target.TakeDamage(0, 237);
        }
        GameAPP.PlaySound(14);
    }
    public virtual void AnimJump()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (col != null && col.enabled)
        {
            disabledJumpCollider = col;
            col.enabled = false;
        }
        var target = FindNearestZombieInRange(3.0f, false);
        if (target != null && target.theStatus != 1)
            transform.position = Vector3.MoveTowards(transform.position, target.transform.position, 1.5f);
        GameAPP.PlaySound(14);
    }
    public virtual void NextStatus()
    {
        if (status == Status.Idle)
        {
            Zombie z = SearchZombie();
            if (z != null)
            {
                jumpTargetPosition = z.transform.position;
                status = Status.Jumping;
                timer = 0f;
                AnimJump();
            }
        }
    }
    public virtual void PositionUpdate()
    {
        if (status == Status.Jumping)
        {
            timer += Time.deltaTime * speed;
            transform.position = Vector3.Lerp(startPos, jumpTargetPosition, Mathf.Clamp01(timer));
            if (timer >= 1f)
            {
                status = Status.Crashing;
                AnimCrash();
                status = Status.Idle;
            }
        }
    }

    private void OnDisable()
    {
        RestoreJumpCollider();
        status = Status.Idle;
    }

    private void RestoreJumpCollider()
    {
        if (disabledJumpCollider != null) disabledJumpCollider.enabled = true;
        disabledJumpCollider = null;
    }

    private Zombie SearchZombie()
    {
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, 1.75f))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) &&
                z.theZombieRow == thePlantRow && Lawnf.InLandStatus(z) && !Lawnf.InDodgeStatus(z))
                return z;
        }
        return null;
    }

    public virtual void Crashed(int level = 0, int soundID = 0, Zombie zombie = null)
    {
        if (TravelRoguePlant.HasCrushProtection(this)) return;
        base.Crashed();
    }
}
