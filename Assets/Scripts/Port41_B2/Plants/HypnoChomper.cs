using UnityEngine;

public class HypnoChomper : Chomper
{

    protected override void Start()
    {
        base.Start();
        zombieLayer = LayerMask.GetMask("Zombie", "MindControlledZombie");
    }

    protected override bool CanBiteTarget(Zombie target)
    {
        if (target == null || target.beforeDying || target.IsAwaitingVisibleEntrance) return false;
        return target.theStatus is not (1 or 7 or 10 or 12 or 16 or 20 or 21 or 22 or 23 or 24 or 44);
    }

    public override void BiteEvent()
    {
        if (zombie != null && zombie.TryGetComponent(out Zombie target))
        {
            if (TypeMgr.IsGargantuar(target.theZombieType))
                target.TakeSourcedDamage(DamageType.Shieldless, this.ScaleMaLiangDamage(40),
                    (MixData.PlantType)thePlantType);
            else if ((uint)(target.theStatus - 1) > 2u && !target.beforeDying)
            {
                ChompTarget(target);
                return;
            }
        }
        ChompBack();
    }

    protected override void ChompTarget(Zombie target)
    {
        bool dropSeed = target.isMindControlled;
        base.ChompTarget(target);
        if (!dropSeed) return;

        attributeCountdown *= 0.25f;
        Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
        Lawnf.SetDroppedCard(origin + Vector3.up * 0.5f, MixData.PlantType.HypnoShroom);
    }
}
