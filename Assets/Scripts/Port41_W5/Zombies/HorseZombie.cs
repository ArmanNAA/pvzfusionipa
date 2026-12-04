using System.Collections.Generic;
using UnityEngine;

public class HorseZombie : Zombie
{
    public SuperHorse superHorse;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void AnimDestoryHorse()
    {
        theSpeed = Mathf.Max(0.4f, theSpeed * 1.15f);
        GameAPP.PlaySound(11);
    }
    public virtual void AnimFlagUp()
    {
        theSpeed = Mathf.Max(0.4f, theSpeed * 1.15f);
        GameAPP.PlaySound(11);
    }
    public virtual void AnimRevive()
    {
        theSpeed = Mathf.Max(0.4f, theSpeed * 1.15f);
        GameAPP.PlaySound(11);
    }
    public virtual void AnimShoot()
    {
        if (CreateBullet.Instance != null && Board.Instance != null)
        {
            var bGo = CreateBullet.Instance.SetBullet(transform.position.x - 0.5f, transform.position.y + 0.4f, theZombieRow, 0, 0);
            if (bGo != null && bGo.TryGetComponent<Bullet>(out var b)) { b.isZombieBullet = true; b.theBulletDamage = Mathf.Max(20, theAttackDamage); }
        }
    }
    public virtual void CanAttack()
    {
        var a = anim; if (a != null) a.SetBool("isAttacking", false); // 4.1 non-biting guard
    }
    public override void TakeDamage(int theDamageType, int theDamage)
    {
        if (superHorse != null && superHorse.theStatus != 1)
        {
            superHorse.TakeDamage(theDamageType, theDamage);
            return;
        }
        int dmg = (int)GetDamage(theDamage, (DamageType)theDamageType, false, (MixData.PlantType)(-1));
        TakeDamageCore(theDamageType, dmg, damageAlreadyAdjusted: true);
    }

    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long dmg = base.GetDamage(theDamage, theDamageType, fix, fromType);
        if (superHorse != null && superHorse.theStatus != 1) return 0;
        return dmg;
    }

    public virtual void GetDamage()
    {
        GetDamage(0, (DamageType)0, false, (MixData.PlantType)(-1));
    }
    public override void KnockBack(float distance = 1f, int reason = 0) { }

    public override bool CanAttack(IDamageable target) => false;


    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || theStatus != (int)ZombieStatus.Default ||
            isMindControlled || board == null || collision == null ||
            !collision.TryGetComponent<Plant>(out var plant) ||
            plant.thePlantRow != theZombieRow || plant.thePlantHealth <= 0)
            return;

        CrashEntity(collision);
        anim?.Play("wait");
        ChangeStatus((int)ZombieStatus.Rider_waiting);
        GameAPP.PlaySound(141, 0.5f, 1f);
    }

    protected override void DieEvent()
    {
        GameAPP.PlaySound(142, 0.5f, 1f);
    }
}
