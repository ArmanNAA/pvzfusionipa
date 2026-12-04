using System.Collections.Generic;
using UnityEngine;

public class Driver_a : Zombie
{
    public GameObject smoke;
    [SerializeField] private new List<Transform> changeSprites = new List<Transform>();
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("changeSprites2")]
    private List<SpriteRenderer> vehicleDamageSprites = new List<SpriteRenderer>();

    private Rigidbody2D vehicleBody;
    private Vector2 vehicleRootMotion;

    protected override void Awake()
    {
        base.Awake();
        TryGetComponent(out vehicleBody);
        if (anim != null)
            anim.updateMode = AnimatorUpdateMode.AnimatePhysics;
    }

    protected override void Start()
    {
        base.Start();
        GameAPP.PlaySound(76, 0.5f, 1f);
    }

    protected override void MoveXUpdate()
    {
        if (beforeDying || theStatus == (int)ZombieStatus.Dying)
            return;
        if (vehicleBody != null && vehicleBody.isKinematic)
            vehicleRootMotion += (Vector2)anim.deltaPosition;
        else
            base.MoveXUpdate();
    }

    protected override void OnFixedUpdate()
    {
        Vector2 step = vehicleRootMotion;
        vehicleRootMotion = Vector2.zero;
        base.OnFixedUpdate();
        if (vehicleBody != null && vehicleBody.isKinematic && step != Vector2.zero &&
            GameAPP.theGameStatus == 0 && theStatus != (int)ZombieStatus.Dying &&
            !beforeDying && !HasBuff(EffectType.Launch))
        {
            vehicleBody.MovePosition(vehicleBody.position + step);
        }
    }

    public override void SetCold(float time) { }
    public override void SetFreeze(float time) { }
    public override void Buttered(float time = 4f, bool sprite = true) { }
    public override bool CanAttack(IDamageable target) => false;
    public virtual void CanAttack() => anim?.SetBool("isAttacking", false);

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (board == null || GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying ||
            beforeDying || collision == null || IsAwaitingVisibleEntrance)
            return;

        CrashEntity(collision);
    }

    protected override Plant CrashEntity(Collider2D collision, bool inWater = false, float knockBack = 1f)
    {
        if (TryCrushBigDoomNut(this, collision)) return null;
        return CrashLandVehicle(collision, knockBack, KillByCaltrop);
    }

    internal static bool TryCrushBigDoomNut(Zombie source, Collider2D collision)
    {
        if (source.isMindControlled || !collision.TryGetComponent<BigDoomNutBall>(out var ball) ||
            ball.thePlantRow != source.theZombieRow)
            return false;
        ball.TakeCrushContactDamage(source);
        return true;
    }

    protected void DamageChassis(int damage)
    {
        theHealth -= damage;
        var renderers = vehicleDamageSprites.Count > 0 ? vehicleDamageSprites : changeSprites2;
        foreach (SpriteRenderer renderer in renderers)
            lastCraskStatus = Lawnf.ChangeSprite(lastCraskStatus, theHealth, theMaxHealth, renderer);

        foreach (Transform part in changeSprites)
            if (part != null) Lawnf.ChangeSprite(theHealth, theMaxHealth, part.gameObject);
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        DamageChassis(theDamage);
        if (theHealth < theMaxHealth / 3 && smoke != null && !smoke.activeSelf)
        {
            smoke.SetActive(true);
            anim?.SetTrigger("shake");
        }
    }

    public virtual void KillByCaltrop()
    {
        if (beforeDying || theStatus == (int)ZombieStatus.Dying)
            return;

        if (theHealth >= theMaxHealth / 3)
        {
            TakeDamage((int)DamageType.Shieldless, Lawnf.ToInt(theMaxHealth / 3L));
            return;
        }

        beforeDying = true;
        anim?.SetTrigger("shake");
        anim?.SetTrigger("GoDie");
        foreach (Transform part in changeSprites)
            if (part != null) Lawnf.ChangeSprite(0f, theMaxHealth, part.gameObject);
        if (TryGetComponent<Collider2D>(out var collider))
            collider.enabled = false;
        if (smoke != null)
            smoke.SetActive(true);
        Invoke(nameof(DieAndExplode), 2f);
    }

    public virtual void DieAndExplode() => Die(2);

    public override void Die(int reason = 0)
    {
        CancelInvoke(nameof(DieAndExplode));
        base.Die(reason == 1 ? 1 : 2);
    }

    public virtual void DieParticle()
    {
        GameAPP.PlaySound(43, 0.5f, 1f);
        ParticleManager.Instance?.Spawn((ParticleType)36, (Vector3)Position + Vector3.up * 0.6f, 11);
    }

    protected virtual ZombieType DismountedZombieType => ZombieType.JacksonZombie;

    protected override void DieEvent()
    {
        DieParticle();
        if (DeathReason == 1 || IsOutsideBoardBounds() || isMindControlled || board == null)
            return;
        board.createZombie?.SpawnCombatZombie(theZombieRow, (int)DismountedZombieType, Position.x, false);
    }
}
