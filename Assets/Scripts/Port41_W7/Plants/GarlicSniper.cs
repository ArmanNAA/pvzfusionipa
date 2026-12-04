using System.Collections.Generic;
using UnityEngine;

public class GarlicSniper : SniperPea
{
    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    private int shotCount;

    protected override GameObject FireShot()
    {
        GameAPP.PlaySound(40, 0.2f, 1f);
        if (!SearchUniqueZombie(targetZombie)) SearchZombie();
        if (targetZombie == null) return null;

        int interval = Lawnf.TravelUltimate(51) ? 3 : 6;
        bool big = ++shotCount % interval == 0;
        AttackZombie(targetZombie, big ? 1000000 : attackDamage, big ? DamageType.MaxDamage : DamageType.Shieldless);
        if (targetZombie != null && (targetZombie.theStatus == 1 || targetZombie.beforeDying))
            targetZombie = null;
        return null;
    }

    protected override Bullet Shoot1()
    {
        AnimShoot();
        return null;
    }

    protected override void AttackZombie(Zombie zombie, int damage, DamageType theDamageType = DamageType.Shieldless)
    {
        if (zombie == null || zombie.theStatus == 1) return;
        Transform muzzle = transform.Find("Shoot") ?? transform.Find("shoot");
        Vector3 position = muzzle != null ? muzzle.position : transform.position;
        CreateParticle.SetParticle(57, position, board?.VisualRow(zombie.theZombieRow) ?? zombie.theZombieRow);
        zombie.TakeSourcedDamage(theDamageType, damage, MixData.PlantType.GarlicSniper);
        Miasma.SetMiasma(zombie.Position, zombie.theZombieRow, board, true, theDamageType == DamageType.MaxDamage);
    }
}
