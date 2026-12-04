using System.Collections.Generic;
using UnityEngine;

public class MagnetFume : FumeShroom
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

    protected override GameObject FireShot()
    {
        if (GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return null;
        ShootFumes((int)ParticleType.Fume_magnet);
        return null;
    }

    public new virtual void Shoot1()
    {
        AnimShoot();
    }

    protected override void DamageFumeTarget(Zombie target)
    {
        Attack(target);
    }

    protected virtual void Attack(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1 || zombie.isMindControlled) return;
        int damage = Lawnf.ZombieWithIron(zombie) ? 2 * attackDamage : attackDamage;
        zombie.TakeSourcedDamage(DamageType.NormalAll, damage, (MixData.PlantType)thePlantType);
    }
}
