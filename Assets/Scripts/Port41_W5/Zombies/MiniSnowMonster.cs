using System.Collections.Generic;
using UnityEngine;

public class MiniSnowMonster : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void CanAttack()
    {
        var a = anim; if (a != null) a.SetBool("isAttacking", false); // 4.1 non-biting guard
    }


    public override bool CanAttack(IDamageable target) => false;

    public override void SetCold(float time) { }

    public override void SetFreeze(float time) { }

    public override void TakeDamage(int theDamageType, int theDamage)
    {
        if (Random.Range(0, 3) != 0)
            base.TakeDamage(theDamageType, theDamage);
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || isMindControlled || theHealth <= 0f
            || collision == null || !collision.TryGetComponent<Plant>(out var plant)
            || plant.thePlantRow != theZombieRow || plant.isFly || TypeMgr.IsCaltrop(plant.thePlantType)
            || plant is Bamboo)
            return;

        GameAPP.PlaySound(7, 0.5f, 1f);
        plant.FlashOnce();
        int damage = (int)System.Math.Min(int.MaxValue, (double)theHealth);
        plant.TakeDamage(damage);
        Die();
    }
}
