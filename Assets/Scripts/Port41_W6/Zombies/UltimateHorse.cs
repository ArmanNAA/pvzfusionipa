using System.Collections.Generic;
using UnityEngine;

public class UltimateHorse : Zombie
{
    [SerializeField] private List<Transform> changeSprites = new List<Transform>();

    private bool shootable;
    private bool revived;
    private float startRunTimer;

    protected override void Awake()
    {
        base.Awake();
        theStatus = 36;
        attributeCountDown = 0.1f;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        if (attributeCountDown > 0f)
        {
            attributeCountDown -= dt;
            if (attributeCountDown <= 0f) AttributeEvent();
        }
    }

    protected override void MoveUpdate(float dt)
    {
        base.MoveUpdate(dt);
        if (theStatus == 0 && startRunTimer > 0f)
        {
            startRunTimer -= dt;
            if (startRunTimer <= 0f)
            {
                startRunTimer = 0f;
                ChangeStatus((int)ZombieStatus.Horse_run);
                anim?.SetTrigger("run");
            }
        }
    }

    internal void EnableShooting()
    {
        if (theStatus != 1) shootable = true;
    }

    public virtual void AnimDestoryHorse()
    {
        ParticleManager.Instance?.SetParticle(11, Position + Vector2.up * 0.5f, theZombieRow);
    }
    public virtual void AnimFlagUp()
    {
        theSpeed = Mathf.Max(0.4f, theSpeed * 1.15f);
        GameAPP.PlaySound(11);
    }
    public override void Die(int reason = 0)
    {
        if (theStatus == (int)ZombieStatus.Dying) return;
        if (anim == null || anim.runtimeAnimatorController == null)
        {
            base.Die(reason);
            return;
        }
        ChangeStatus((int)ZombieStatus.Dying);
        shootable = false;
        anim.SetTrigger("GoDie");
    }

    public virtual void AnimRevive()
    {
        if (revived || theStatus != (int)ZombieStatus.Dying) return;
        revived = true;
        Transform axis = shadow != null ? shadow.transform : transform;
        Vector3 position = axis.childCount > 0 ? axis.GetChild(0).position : axis.position;
        ParticleManager.Instance?.SetParticle(121, position + Vector3.up * 0.5f, theZombieRow);
        ScreenShake.TriggerShake(0.15f);
        GameAPP.PlaySound(40, 0.5f, 1f);

        if (!isMindControlled && CreateZombie.Instance != null)
        {
            var rider = CreateZombie.Instance.SpawnCombatZombie(theZombieRow, (int)ZombieType.UltimateHorse2, position.x, false);
            if (rider != null && rider.TryGetComponent<UltimateHorse2>(out var dismounted))
            {
                dismounted.theMaxHealth = theMaxHealth / 2;
                dismounted.theHealth = dismounted.theMaxHealth;
                dismounted.UpdateHealthText();
            }
        }

        ExplodeCurse();
        base.Die(2);
    }

    protected override void DieEvent() => GameAPP.PlaySound(142, 0.5f, 1f);

    public virtual void AnimShoot()
    {
        if (shoot == null || theStatus == 1 || GameAPP.bulletPrefab[229] == null) return;
        Vector3 muzzle = shoot.position;
        var shot = Port41BulletHelper.SpawnBullet(muzzle.x, muzzle.y - 0.1f, theZombieRow, 229, 0, 80);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return;
        bullet.isZombieBullet = !isMindControlled;
        bullet.StraightSpeed *= 2f;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }
    public virtual void AttributeEvent()
    {
        attributeCountDown = 0.1f / (0.2f + 0.8f * Mathf.Clamp01(theSpeed));
        if (shootable) anim?.SetTrigger("shoot");
        Recover(200f);
        if (Random.Range(0, 3) == 0)
            foreach (var plant in Lawnf.GetAllPlants(board))
                if (CanReceiveHorseCurse(plant))
                    EffectManager.SetEffect(plant, EffectType.Curse, 0.2f);
    }
    public override void Buttered(float time = 4f, bool sprite = true) { }

    public override void SetFreeze(float time) { }

    public override void SetMindControl(bool mustControl = false) { }
    public virtual void CanAttack()
    {
        isAttacking = false;
    }

    public override bool CanAttack(IDamageable target) => false;
    public virtual void ExplodeCurse()
    {
        foreach (var plant in Lawnf.GetAllPlants(board))
        {
            if (plant != null && plant.GetEffects().TryGetValue(EffectType.Curse, out var curse) && curse is PlantCurseEffect)
            {
                plant.RealTakeDamage((int)curse.Value);
                if (plant != null) curse.OnRemove();
            }
        }
    }

    public virtual void Instead()
    {
        if (theHealth > 0) theHealth = Mathf.Min(theMaxHealth, theHealth + 50f);
    }
    public override void KnockBack(float distance = 1f, int reason = 0) { }


    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        return theDamageType == DamageType.MaxDamage ? System.Math.Min(damage, 5000L) : damage;
    }


    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) => TakeCharredDamage(damage, reportType, fix, damageType);

    protected override void Start()
    {
        base.Start();
        if (GameAPP.theGameStatus == 0 && anim != null) anim.Play("tohorse");
        CreateParticle.SetParticle(9, transform.position, theZombieRow);
        AdjustPosition();
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || theStatus != (int)ZombieStatus.Horse_run || IsAwaitingVisibleEntrance ||
            collision == null || !collision.TryGetComponent<Plant>(out var target) || target.thePlantRow != theZombieRow || target.thePlantHealth <= 0)
            return;
        foreach (var plant in Lawnf.GetRangePlants(target.thePlantColumn, target.thePlantRow, 2, 2))
            if (CanReceiveHorseCurse(plant))
                EffectManager.SetEffect(plant, EffectType.Curse, 10f);
        anim?.SetTrigger("crash");
        ChangeStatus((int)ZombieStatus.Horse_hit);
        startRunTimer = 10f;
        shootable = false;
        GameAPP.PlaySound(141, 0.5f, 1f);
    }

    private static bool CanReceiveHorseCurse(Plant plant) => plant != null && plant.thePlantHealth > 0 &&
        !plant.isPot && !plant.isLily && !TypeMgr.FlyingPlants(plant.thePlantType);

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        if (changeSprites == null) return;
        foreach (var sprite in changeSprites)
            if (sprite != null) Lawnf.ChangeSprite(theHealth, theMaxHealth, sprite.gameObject);
    }
}
