using System.Collections.Generic;
using UnityEngine;

public class UltimateMachineNutZombie : SuperMachineNutZombie
{
    private int level = 1;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void Instead() { }

    public override void SetMindControl(bool mustControl = false) { }

    public override void SetMindControl(int controlLevel) { }

    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false,
        MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        return System.Math.Min(damage, level * 300L);
    }


    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) =>
        TakeSourcedDamage(DamageType.Explode, damage, reportType, fix);
}
