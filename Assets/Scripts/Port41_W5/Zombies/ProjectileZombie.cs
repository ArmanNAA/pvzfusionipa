using UnityEngine;

public class ProjectileZombie : Zombie
{
    public Vector2 v;
    public Vector2 a;

    private Rigidbody2D body;

    protected override void Awake()
    {
        base.Awake();
        body = GetComponent<Rigidbody2D>();
    }

    protected override void Start()
    {
        base.Start();
        theHealth = 1000f;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (shadow == null || Mouse.Instance == null) return;
        float x = transform.position.x;
        shadow.transform.SetPositionAndRotation(new Vector3(x, Mouse.Instance.GetLandY(x, theZombieRow), 0f),
            Quaternion.identity);
    }

    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        if (GameAPP.theGameStatus == 0 && theStatus != 1) RbUpdate();
    }

    protected override void OnAnimatorMove() { }

    public virtual void RbUpdate()
    {
        if (body == null || board == null || Mouse.Instance == null) return;
        body.velocity = v;
        v += a * Time.fixedDeltaTime;
        if (board.boardTag.isHugeGravity)
            v.y += Physics2D.gravity.y * Time.fixedDeltaTime;
        body.rotation = Lawnf.GetRotateFromSpeed(body.velocity).eulerAngles.z + 180f;

        Vector2 position = transform.position;
        float groundY = Mouse.Instance.GetLandY(position.x, theZombieRow) + 0.7f;
        if (position.y > groundY || body.velocity.y > 0f) return;

        int zombieDamage = board.boardTag.imZombieBoss ? 15000 : 1800;
        SpiderWeapon.ExplodeAt(board, position, theZombieRow, isMindControlled, DamageType.Normal, zombieDamage);
        Die(2);
    }

    protected override void OnTriggerStay2D(Collider2D collision) { }
    public override void Die(int reason = 0) => base.Die(2);
    protected override void BodyTakeDamage(int theDamage) => theHealth -= theDamage;
    public override bool CanAttack(IDamageable target) => false;
    public virtual void CanAttack() { }
    public override void PositionUpdate() { }
    public override void AddPoisonLevel() { }
    public override void BeSmall(float scale = 0.7f) { }
    public override void Buttered(float time = 4f, bool sprite = true) { }
    public override void Garliced(bool playSound = false, bool certainRow = false) { }
    public override void KnockBack(float distance = 1f, int reason = 0) { }
    public override void SetCold(float time) { }
    public override void SetFreeze(float time) { }
    public override void SetMindControl(bool mustControl = false) { }
    public override void SetJalaed() { }
    public override void SetEmbered(bool ulti = false) { }
    public override void SetPoison(float time = 10f) { }
    public override void SetPortaled(float timer = 1.5f) { }
    public override void UpdateHealthText()
    {
        var healthText = GetComponentInChildren<TMPro.TextMeshPro>(true);
        if (healthText != null) healthText.text = string.Empty;
    }

    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false,
        MixData.PlantType fromType = (MixData.PlantType)(-1)) => theDamage;
}
