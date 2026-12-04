using System.Collections.Generic;
using UnityEngine;

public class IceChomper : Chomper
{

    protected override float ChompRange
    {
        get => base.ChompRange + 1f;
        set => base.ChompRange = value;
    }

    private readonly HashSet<Zombie> biteTargets = new HashSet<Zombie>();

    public override void BiteEvent()
    {
        Vector2 origin = shoot != null ? shoot.position : transform.position;
        ParticleManager.Instance?.SetParticle((int)ParticleType.IceBallExplode, origin, thePlantRow);

        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target) && target.HasBuff(EffectType.Freeze))
        {
            base.BiteEvent();
        }
        else
        {
            ChompBack();
        }

        if (board == null) return;

        biteTargets.Clear();
        foreach (var hit in Physics2D.OverlapCircleAll(origin, 2f, zombieLayer != 0 ? zombieLayer : ~0))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out Zombie nearby) || nearby.board != board ||
                !Lawnf.InPcLandStatus(nearby.theStatus) ||
                Mathf.Abs(nearby.theZombieRow - thePlantRow) > 1 || !biteTargets.Add(nearby))
                continue;

            nearby.SetCold(15f);
            nearby.AddfreezeLevel(51);
            nearby.TakeSourcedDamage(DamageType.MaxDamage, attackDamage, (MixData.PlantType)thePlantType);
        }
        biteTargets.Clear();
    }

    protected override void ChompTarget(Zombie target)
    {
        base.ChompTarget(target);
        Vector2 origin = shoot != null ? shoot.position : transform.position;
        board?.boardAction.CreateFreeze(origin, 1f);
    }
}
