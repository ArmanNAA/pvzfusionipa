using System.Collections.Generic;
using UnityEngine;

public class UltimateFootballDrownZombie : FootballDrown
{
    public GameObject weapon;
    public GameObject w;

    protected float _portActionTimer = 2.5f;
    private DrownProjectile activeWeapon;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        _portActionTimer -= dt;
        if (_portActionTimer <= 0f && theFreezeCountDown <= 0f)
        {
            _portActionTimer = 3.2f;
            AnimShoot();
        }
    }

    public virtual void AnimShoot()
    {
        if (CreateBullet.Instance != null && Board.Instance != null)
        {
            var bGo = CreateBullet.Instance.SetBullet(transform.position.x - 0.5f, transform.position.y + 0.4f, theZombieRow, 0, 0);
            if (bGo != null && bGo.TryGetComponent<Bullet>(out var b)) { b.isZombieBullet = true; b.theBulletDamage = Mathf.Max(20, theAttackDamage); }
        }
    }
    protected override void AttackPlant(Plant plant)
    {
        if (plant != null && !plant.OnEat(this)) AttackEffect(plant);
    }

    public new virtual void AttackEffect(Plant plant)
    {
        if (plant == null || plant.thePlantHealth <= 0 || (plant is GoldHypnoDoom && !plant.isAshy)) return;
        plant.FlashOnce();
        if (!plant.isAshy)
        {
            int damage = Lawnf.ToInt((long)theAttackDamage + System.Math.Max(60L, (long)(plant.thePlantHealth * 0.2)));
            plant.TakeDamage(damage, (int)DamageType.CherryExplode);
            if (plant.thePlantHealth <= 0) GameAPP.PlaySound(11, 0.5f, 1f);
        }
        EffectManager.SetEffect(plant, EffectType.Wet, 5f);
    }
    public virtual void AttributeEvent()
    {
        if (CreateZombie.Instance != null)
        {
            var go = CreateZombie.Instance.SetZombie(theZombieRow, 202, transform.position.x, false);
            if (go != null && go.TryGetComponent<Zombie>(out var nz) && board != null)
                board.SetHealthInTravel(nz);
        }
    }
    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }

    protected override void LaunchDrownWeapon(Vector2 shadowPosition, Plant target)
    {
        GetDrownWeapon();
    }

    public virtual DrownProjectile GetDrownWeapon()
    {
        Transform origin = transform.Find("Shoot");
        if (board == null || weapon == null || origin == null) return null;
        if (w != null) Destroy(w);

        var projectile = Instantiate(weapon, origin.position, Quaternion.Euler(0f, 0f, -17f), board.transform);
        var drown = projectile.GetComponent<DrownProjectile>();
        if (drown == null)
        {
            Destroy(projectile);
            return null;
        }

        activeWeapon = drown;
        drown.SetBigDrownWeapon(board, theZombieRow, Lawnf.ToInt(TotalAllHealth));
        return drown;
    }

    protected override void DieEvent()
    {
        if (activeWeapon != null) activeWeapon.Die();
        base.DieEvent();
    }
    public override void KnockBack(float distance = 1f, int reason = 0)
    {
        AdjustPosition();
    }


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
        attributeCount = Random.Range(2, 4);
    }
}
