using UnityEngine;
using UnityEngine.Rendering;

public class ImpZombie : Zombie
{
    private float Vy;
    private Transform realShadow;
    private float Vx;
    private bool landingTriggered;
    public int fromRow;

    protected override void Awake()
    {
        base.Awake();
        realShadow = transform.Find("RealShadow");
        if (realShadow != null && realShadow.TryGetComponent<SortingGroup>(out var group))
            group.sortAtRoot = true;
    }

    internal bool IsAirborne => theStatus == (int)ZombieStatus.Imp_fly;

    public virtual void Thrown()
    {
        fromRow = theZombieRow;
        Vy = 1f;
        Vx = Mouse.Instance != null && Mouse.Instance.GetColumnFromX(transform.position.x) <= 5 ? -2f : -3f;
        landingTriggered = false;
        ChangeStatus((int)ZombieStatus.Imp_fly);
        transform.Translate(0f, 1.5f, 0f);
        if (anim != null) anim.Play("thrown");
    }

    public void StartLand()
    {
        if (!IsAirborne || beforeDying) return;

        ChangeStatus((int)ZombieStatus.Imp_Land);
        Vx = -1.5f;
        Vy = 0f;
    }

    public void Land()
    {
        if (theStatus != (int)ZombieStatus.Imp_Land) return;

        ChangeStatus((int)ZombieStatus.Default);
        StopFlight();
    }

    public override void BeSmall(float scale = 0.5f)
    {
        Die(2);
    }

    public override void SetFreeze(float time)
    {
        if (theStatus == (int)ZombieStatus.Default)
            base.SetFreeze(time);
        else if (theStatus != (int)ZombieStatus.Dying)
            SetCold(time + 10f);
    }

    public override void Buttered(float time = 4f, bool sprite = false)
    {
        if (theStatus == (int)ZombieStatus.Default)
            base.Buttered(time, true);
    }

    protected override void OnAnimatorMove()
    {
        if (theStatus == (int)ZombieStatus.Default)
            base.OnAnimatorMove();
    }

    protected override void PositionUpdate(float dt)
    {
        if (GameAPP.theGameStatus != 0 || Mouse.Instance == null || beforeDying
            || (!IsAirborne && theStatus != (int)ZombieStatus.Imp_Land))
            return;

        Vector3 position = transform.position;
        if (IsAirborne && !landingTriggered)
        {
            int laneDistance = Mathf.Abs(theZombieRow - fromRow);
            Vy -= 4.5f * (laneDistance == 0 ? 1 : laneDistance) * dt;
            position.x += Vx * dt;
            position.y += Vy * dt;
            float ground = LandingHeight(position.x);
            if (Vy < 0f && position.y <= ground)
            {
                landingTriggered = true;
                position.y = ground;
                if (anim != null && anim.runtimeAnimatorController != null)
                    anim.SetTrigger("landing");
                else
                {
                    StartLand();
                    Land();
                }
            }
        }
        else if (theStatus == (int)ZombieStatus.Imp_Land)
        {
            position.x += Vx * dt;
            position.y = LandingHeight(position.x);
        }

        transform.position = position;
        if (realShadow != null)
            realShadow.position = new Vector3(position.x, LandingHeight(position.x), realShadow.position.z);
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        base.BodyTakeDamage(theDamage);
        if (theStatus == (int)ZombieStatus.Dying)
            StopFlight();
    }

    protected override void DieEvent()
    {
        StopFlight();
    }

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null) return;

        if (arm.TryGetComponent<Renderer>(out var renderer))
            renderer.enabled = false;
        if (arm.transform.childCount > 0 && arm.transform.GetChild(0).TryGetComponent<Renderer>(out var damagedArm))
            damagedArm.enabled = true;
    }

    private float LandingHeight(float x)
    {
        return Mouse.Instance.GetLandY(x, theZombieRow) + (board != null && board.boardTag.isRoof ? 0.3f : 0f);
    }

    private void StopFlight()
    {
        Vx = 0f;
        Vy = 0f;
        if (TryGetComponent<Rigidbody2D>(out var body))
            body.velocity = Vector2.zero;
    }
}
