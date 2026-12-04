using UnityEngine;

public class PogoZombie : Zombie
{
    private bool _lostPogo;
    private float _hopCooldown;
    private Rigidbody2D body;
    private bool pauseBeforePlant;
    private bool startedJump;
    [SerializeField] private int wait;
    protected float Vx;
    protected float Vy;

    private bool IsBasicPogo => theZombieType == (int)ZombieType.PogoZombie;

    protected override void Awake()
    {
        base.Awake();
        body = GetComponent<Rigidbody2D>();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (IsBasicPogo)
        {
            PositionUpdate();
            return;
        }
        if (GameAPP.theGameStatus != 0 || _lostPogo || theStatus != 0 || theFreezeCountDown > 0f) return;
        if (_hopCooldown > 0f)
        {
            _hopCooldown -= Time.fixedDeltaTime;
            return;
        }
        if (shadow == null) return;
        Collider2D[] cols = Physics2D.OverlapBoxAll(shadow.transform.position + new Vector3(-0.6f, 0.5f, 0f), new Vector2(0.8f, 1.5f), 0f, plantLayer);
        foreach (Collider2D c in cols)
        {
            if (c != null && c.CompareTag("Plant") && c.TryGetComponent<Plant>(out var p) && p.thePlantRow == theZombieRow && !TypeMgr.IsCaltrop(p.thePlantType))
            {
                if (TypeMgr.IsTallNut(p.thePlantType))
                {
                    JumpFail();
                }
                else
                {
                    _hopCooldown = 1.4f;
                    transform.position += new Vector3(-1.4f, 0f, 0f);
                    LandSound();
                }
                break;
            }
        }
    }

    public virtual void JumpFail()
    {
        if (IsBasicPogo)
        {
            if (wait != 1 || pauseBeforePlant || beforeDying || shadow == null || theStatus != (int)ZombieStatus.Polo_jump)
                return;
            Vector2 foot = Position;
            foreach (Collider2D hit in Physics2D.OverlapBoxAll(foot, new Vector2(1f, 2f), 0f, plantLayer))
            {
                if (!hit.TryGetComponent<Plant>(out var plant) || plant.thePlantRow != theZombieRow
                    || plant.shadow == null || !TypeMgr.IsTallNut(plant.thePlantType) || plant.shadow.transform.position.x >= foot.x)
                    continue;
                GameAPP.PlaySound(64, 0.5f, 1f);
                LoseJumper();
                AdjustPosition(new Vector3(plant.shadow.transform.position.x + 0.5f, foot.y, 0f));
                ParticleManager.Instance?.SetParticle(23, Position + Vector2.up * 1.75f, theZombieRow);
                break;
            }
            return;
        }
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        GameAPP.PlaySound(64, 0.5f, 1f);
        LoseJumper();
        AdjustPosition();
    }

    public void LoseJumper()
    {
        if (!_lostPogo)
        {
            _lostPogo = true;
            if (IsBasicPogo)
            {
                if (theStatus != (int)ZombieStatus.Dying)
                    theStatus = (int)ZombieStatus.Default;
                if (body != null)
                    body.velocity = Vector2.zero;
            }
            else
                theOriginSpeed = 0.8f;
            if (anim != null) anim.SetTrigger("walk");
        }
    }

    public virtual void LandSound()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        GameAPP.PlaySound(109, 0.5f, 1f);
        if (!IsBasicPogo)
            return;
        if (pauseBeforePlant)
        {
            if (startedJump)
            {
                pauseBeforePlant = false;
                wait = 2;
            }
            startedJump = true;
        }
        if (wait > 0)
            wait--;
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (!_lostPogo) return;
        base.OnTriggerStay2D(collision);
    }

    protected override void Start()
    {
        base.Start();
        if (IsBasicPogo)
        {
            theStatus = (int)ZombieStatus.Polo_jump;
            anim?.SetFloat("jumpSpeed", Random.Range(1.1f, 1.4f));
        }
        else
            theOriginSpeed = Random.Range(1.4f, 1.8f);
    }

    protected virtual void ChangeArmSpirte(GameObject arm)
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        if (arm != null && arm.TryGetComponent<Renderer>(out var r)) r.enabled = false;
    }

    protected override void OnFixedUpdate()
    {
        if (IsBasicPogo && GameAPP.theGameStatus == 0 && theStatus == (int)ZombieStatus.Polo_jump && !isMindControlled && wait == 0)
            PoloUpdate();
        base.OnFixedUpdate();
    }

    public virtual void PoloUpdate()
    {
        if (IsBasicPogo)
        {
            if (shadow == null)
                return;
            Vector2 foot = Position;
            foreach (Collider2D hit in Physics2D.OverlapBoxAll(foot + Vector2.up, new Vector2(1f, 2f), 0f, plantLayer))
            {
                if (!hit.TryGetComponent<Plant>(out var plant) || plant.thePlantRow != theZombieRow
                    || plant.isFly || TypeMgr.IsCaltrop(plant.thePlantType) || plant.shadow == null
                    || plant.shadow.transform.position.x >= foot.x)
                    continue;
                pauseBeforePlant = true;
                wait = 2;
                break;
            }
            return;
        }
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        if (Physics2D.OverlapBoxAll(transform.position, new Vector2(0.8f, 1f), 0f).Length > 0 && TryGetComponent<Rigidbody2D>(out var rb))
        {
            rb.velocity = new Vector2(-theSpeed, rb.velocity.y);
        }
    }

    public virtual void PositionUpdate()
    {
        if (!IsBasicPogo || body == null || _lostPogo)
            return;
        if (GameAPP.theGameStatus != 0 || theStatus != (int)ZombieStatus.Polo_jump || pauseBeforePlant || isStopped)
        {
            body.velocity = Vector2.zero;
            return;
        }
        float horizontal = theSpeed * (wait == 0 ? 0.8f : 1.7f) * (isMindControlled ? 1f : -1f);
        body.velocity = new Vector2(horizontal, 0f);
        AdjustPosition();
    }

    protected override void OnAnimatorMove()
    {
        if (!IsBasicPogo || _lostPogo)
            base.OnAnimatorMove();
    }

    public override void ChangeRow(int targetRow)
    {
        if (!IsBasicPogo || _lostPogo)
            base.ChangeRow(targetRow);
    }

    public override void SetFreeze(float time)
    {
        if (IsBasicPogo && !_lostPogo)
            SetCold(15f);
        else
            base.SetFreeze(time);
    }
}
