using UnityEngine;

public class SniperChomper : SniperPea
{
    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        GameAPP.PlaySound(49);
        return base.Shoot1();
    }

    protected override void AttackZombie(Zombie target, int damage, DamageType damageType = DamageType.Shieldless)
    {
        if (!SearchUniqueZombie(target) || target.IsAwaitingVisibleEntrance) return;
        bool resistant = damageType == DamageType.MaxDamage
            ? TypeMgr.IsBossZombie(target.theZombieType)
            : TypeMgr.IsGargantuar(target.theZombieType);
        if (!resistant) target.Die(2);
        if (target != null && target.theStatus != (int)ZombieStatus.Dying && !target.beforeDying)
            base.AttackZombie(target, damage, damageType);
    }
}
