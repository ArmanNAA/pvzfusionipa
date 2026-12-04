using System.Collections.Generic;
using UnityEngine;

public class YellowFootball : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void CanAttack()
    {
        theAttackTarget = null;
        isAttacking = false;
        anim?.SetBool("isAttacking", false);
    }
    public override bool CanAttack(IDamageable target) => false;

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (isAttacking || theAttackTarget != null) CanAttack();
    }

    public virtual void ChangeArmSpirte() { }

    protected override void ChangeArmSpirte(GameObject arm) { }

    protected override int FirstArmorTakeDamage(int damage)
    {
        if (damage < theFirstArmorHealth)
        {
            theFirstArmorHealth -= damage;
            FirstArmorBroken();
            return 0;
        }

        int overflow = damage - theFirstArmorHealth;
        Destroy(theFirstArmor);
        FirstArmorFall();
        theFirstArmorHealth = 0;
        theFirstArmorType = 0;
        theFirstArmor = null;
        return overflow;
    }

    protected override void FirstArmorFall()
    {
        AddBodyPartCollisionPlane(ZombieArmorCrackVisual.ShowFall(this));
    }

    public virtual void FirstArmorBroken()
    {
        ZombieArmorCrackVisual.Apply(theFirstArmor, theFirstArmorHealth, theFirstArmorMaxHealth);
    }
}
