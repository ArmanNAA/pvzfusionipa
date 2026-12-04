using UnityEngine;

public class Jackbox_b : Jackbox_a
{
    private const int Hopping = 14;
    private const int PreparingJump = 19;
    private const int Airborne = 20;

    protected float waitTime;
    protected bool jumped;
    protected float jumpX;
    private Rigidbody2D body;
    private float verticalSpeed;

    protected override void Awake()
    {
        base.Awake();
        body = GetComponent<Rigidbody2D>();
        theStatus = Hopping;
    }

    protected override void Start()
    {
        base.Start();
        jumpX = (board?.SceneLayout?.Bounds.xMax ?? 8.2f) - 2.5f;
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || isStopped || isFrozen
            || anim == null || body == null || jumped || isMindControlled) return;
        float x = shadow != null ? shadow.transform.position.x : transform.position.x;
        if (x <= 1.5f || x >= jumpX)
        {
            if (theStatus == PreparingJump) theStatus = Hopping;
            return;
        }

        if (theStatus != 0) theStatus = PreparingJump;
        body.velocity = Vector2.zero;
        waitTime += Time.deltaTime;
        if (waitTime < 5f) return;

        jumped = true;
        verticalSpeed = 6f;
        anim.SetTrigger("jump");
    }

    public override void AnimPop()
    {
        base.AnimPop();
    }

    public override void BigJump()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || body == null) return;
        theStatus = Airborne;
        if (shadow != null && shadow.TryGetComponent<SpriteRenderer>(out var sprite)) sprite.enabled = false;
    }

    protected override void OnAnimatorMove()
    {
        if (theStatus == 0) base.OnAnimatorMove();
    }

    public override void PositionUpdate()
    {
        if (body == null) return;
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || theStatus == PreparingJump || isStopped || isFrozen)
        {
            body.velocity = Vector2.zero;
            return;
        }
        if (theStatus != Airborne)
        {
            if (theStatus == Hopping) base.PositionUpdate();
            return;
        }

        body.velocity = new Vector2(-4.25f, verticalSpeed);
        verticalSpeed -= 10f * Time.fixedDeltaTime;
        if (verticalSpeed >= 0f || Mouse.Instance == null) return;

        Vector3 foot = shadow != null ? shadow.transform.position : transform.position;
        float groundY = Mouse.Instance.GetLandY(foot.x, theZombieRow);
        if (board != null && board.boardTag.isRoof) groundY += 0.3f;
        if (foot.y > groundY) return;

        theStatus = Hopping;
        anim?.SetTrigger("jumpOver");
        if (shadow != null && shadow.TryGetComponent<SpriteRenderer>(out var sprite)) sprite.enabled = true;
        body.velocity = Vector2.zero;
        foot.y = groundY;
        AdjustPosition(foot);
    }
}
