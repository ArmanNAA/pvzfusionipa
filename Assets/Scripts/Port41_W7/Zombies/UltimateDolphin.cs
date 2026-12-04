using System.Collections.Generic;
using UnityEngine;

public class UltimateDolphin : Zombie
{
    private const float StageInterval = 10f;
    private const float AttributeInterval = 0.5f;
    private const float LandingRadius = 2f;

    private float nextStageTimer;
    private bool jumping;

    public List<SpriteRenderer> angrySprites = new List<SpriteRenderer>();
    public List<SpriteRenderer> normalSprites = new List<SpriteRenderer>();

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = AttributeInterval;
        nextStageTimer = StageInterval;
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying) return;

        if (theSpeed == 0f || attributeCountDown <= 0f) return;
        attributeCountDown = Mathf.Max(0f, attributeCountDown - Time.deltaTime);
        if (attributeCountDown == 0f)
            AttributeEvent();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        OnFixedUpdate();
    }

    public new virtual void OnFixedUpdate()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying) return;
        base.OnFixedUpdate();
        nextStageTimer -= Time.fixedDeltaTime;
        if (nextStageTimer > 0f) return;
        nextStageTimer = StageInterval;

        if (theStatus == (int)ZombieStatus.Default)
            Angry();
        else if (theStatus == (int)ZombieStatus.Raised)
            Peace();
    }

    public virtual void Angry()
    {
        this.GetExtraState().uniqueSpeed = 2f;
        anim?.SetTrigger("jump");
        jumping = true;
        isAttacking = false;
        theAttackTarget = null;
        anim?.SetBool("isAttacking", false);
        SetSprites(angrySprites, true);
        SetSprites(normalSprites, false);
        ChangeStatus((int)ZombieStatus.Raised);
    }

    public virtual void Peace()
    {
        this.GetExtraState().uniqueSpeed = 1f;
        SetSprites(angrySprites, false);
        SetSprites(normalSprites, true);
        ChangeStatus((int)ZombieStatus.Default);
    }

    private static void SetSprites(List<SpriteRenderer> sprites, bool visible)
    {
        if (sprites == null) return;
        foreach (var sprite in sprites)
        {
            if (sprite != null)
                sprite.enabled = visible;
        }
    }

    public virtual void AttributeEvent()
    {
        if (theStatus == (int)ZombieStatus.Dying) return;
        attributeCountDown = AttributeInterval;
        if (board == null || board.roadNum <= 0 || Mouse.Instance == null) return;

        int row = Random.Range(0, board.roadNum);
        float x = Lawnf.GetBoxXFromColumn(11);
        float y = Mouse.Instance.GetLandY(x, row) + 0.5f;
        if (SpawnCherry(new Vector2(x, y), row, BulletMoveWay.Left) == null) return;

        attributeCount++;
        if (attributeCount == 2 || theStatus == (int)ZombieStatus.Raised)
        {
            attributeCount = 0;
            anim?.SetTrigger("shoot");
        }
    }

    public virtual void AnimShoot()
    {
        if (theStatus == (int)ZombieStatus.Dying || shoot == null) return;
        Bullet bullet = SpawnCherry(shoot.position, theZombieRow, BulletMoveWay.Throw);
        if (bullet != null)
            bullet.gameObject.AddComponent<UltimateDolphinCherryThrow>().Begin(bullet, new Vector2(-6f, -3f));
    }

    public virtual CreateBullet.BulletType GetBulletType() => theStatus == (int)ZombieStatus.Raised
        ? CreateBullet.BulletType.SuperCherry
        : CreateBullet.BulletType.Cherry;

    private Bullet SpawnCherry(Vector2 position, int row, BulletMoveWay movement)
    {
        var factory = CreateBullet.Instance;
        if (factory == null) return null;
        GameObject projectile = factory.SetBullet(position.x, position.y, row, (int)GetBulletType(), (int)movement);
        if (projectile == null || !projectile.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.Damage = theAttackDamage;
        bullet.isZombieBullet = true;
        return bullet;
    }

    public virtual void Landing()
    {
        jumping = false;
        GameAPP.PlaySound(74, 0.5f, 1f);
        if (shadow == null) return;

        foreach (var collider in Physics2D.OverlapCircleAll(shadow.transform.position, LandingRadius, plantLayer))
        {
            if (collider == null || (int)collider.contactCaptureLayers == 0 ||
                !collider.TryGetComponent<Plant>(out var plant) || plant.thePlantRow != theZombieRow ||
                plant.isFly || TypeMgr.FlyingPlants(plant.thePlantType))
                continue;

            plant.TakeDamage(theAttackDamage);
            plant.FlashOnce();
        }
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (!jumping)
            base.OnTriggerStay2D(collision);
    }

    public new virtual void AttackUpdate()
    {
        if (!jumping)
            base.AttackUpdate();
    }

    public new virtual void PlayEatSound2()
    {
        if (jumping || GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying ||
            theAttackTarget == null)
            return;

        if (theAttackTarget.TryGetComponent<Plant>(out var plant) && plant.thePlantRow == theZombieRow)
        {
            PlayBiteSound();
            plant.TakeDamage(theAttackDamage, (int)DamageType.Shieldless);
            plant.FlashOnce();
        }
        else if (theAttackTarget.TryGetComponent<Zombie>(out var zombie) && zombie.theZombieRow == theZombieRow &&
                 zombie.isMindControlled != isMindControlled)
        {
            PlayBiteSound();
            zombie.TakeDamage((int)DamageType.Shieldless, theAttackDamage);
        }
        else if (theAttackTarget.TryGetComponent<IZEBrains>(out var brains) && !isMindControlled)
        {
            PlayBiteSound();
            brains.theHealth -= theAttackDamage;
            brains.FlashOnce();
        }
    }

    private static void PlayBiteSound() =>
        GameAPP.PlaySound((SoundType)Random.Range((int)SoundType.SnowShield, (int)SoundType.SnowShield3));

    public override void Buttered(float time = 4f, bool sprite = true) { }

    public override void SetMindControl(bool mustControl = false) { }

    public override void SetFreeze(float time) { }

    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) => TakeCharredDamage(damage, reportType, fix, damageType);

    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false,
        MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        return theDamageType == DamageType.MaxDamage ? System.Math.Min(damage, 5000L) : damage;
    }


    public virtual void GetDamage()
    {
        GetDamage(0, DamageType.Normal);
    }
}

// The legacy hostile bullet update moves horizontally regardless of the movement mode.
internal sealed class UltimateDolphinCherryThrow : MonoBehaviour
{
    private Bullet bullet;
    private Vector2 velocity;

    internal void Begin(Bullet projectile, Vector2 initialVelocity)
    {
        bullet = projectile;
        velocity = initialVelocity;
        bullet.StraightSpeed = 0f;
    }

    private void FixedUpdate()
    {
        if (GameAPP.theGameStatus != 0 || bullet == null || bullet.hasHitTarget) return;

        float step = Time.fixedDeltaTime;
        if (Board.Instance != null && Board.Instance.boardTag.isHugeGravity)
            velocity.y -= Mathf.Abs(Physics2D.gravity.y) * step;
        Vector3 position = transform.position + (Vector3)(velocity * step);
        transform.position = position;

        float landY = Mouse.Instance != null
            ? Mouse.Instance.GetLandY(position.x, bullet.theBulletRow)
            : Lawnf.GetBoxYFromRow(bullet.theBulletRow);
        if (bullet.shadow != null)
            bullet.shadow.transform.position = new Vector3(position.x, landY + 0.2f, position.z);
        if (velocity.y >= 0f || position.y >= landY + 0.5f) return;

        bullet.hasHitTarget = true;
        bullet.isLand = true;
        bullet.HitLand();
        EventManager.TriggerEvent(GameEvent.OnBulletHitLand, bullet);
    }
}
