using UnityEngine;

public class ChomperBlover : Chomper
{
    protected override float ChompRange
    {
        get => base.ChompRange * 0.5f;
        set => base.ChompRange = value;
    }

    protected override void Awake()
    {
        base.Awake();
        isFly = true;
    }

    protected override bool CanBiteTarget(Zombie target)
    {
        if (target == null || target.isMindControlled || target.beforeDying || target.IsAwaitingVisibleEntrance
            || target.HasBuff(EffectType.ZombieCurse))
        {
            return false;
        }

        switch ((ZombieStatus)target.theStatus)
        {
            case ZombieStatus.Dying:
            case ZombieStatus.Snokle_inWater:
            case ZombieStatus.Miner_digging:
            case ZombieStatus.Boss:
            case ZombieStatus.Bungi_wating:
            case ZombieStatus.Bungi_down:
            case ZombieStatus.Bungi_up:
            case ZombieStatus.Bungi_awake:
                return false;
            default:
                return true;
        }
    }
}
