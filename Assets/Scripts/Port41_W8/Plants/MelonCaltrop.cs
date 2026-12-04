using System.Collections.Generic;
using UnityEngine;

public class MelonCaltrop : Caltrop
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
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    protected override void HitContactTarget(Zombie zombie) => OnAttack(zombie);
    protected virtual void OnAttack(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1) return;
        zombie.TakeSourcedDamage(DamageType.Shieldless, this.ScaleMaLiangDamage(attackDamage), (MixData.PlantType)thePlantType);
        zombie.Launch();
    }

    public virtual void OnAttack()
    {
        OnAttack(FindNearestZombieInRange(2.5f));
    }
}
