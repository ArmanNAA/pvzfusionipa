using System.Collections.Generic;
using UnityEngine;

public class UltimateFly : CactusBlover
{
    private bool IsBeamTarget(Zombie zombie)
    {
        return zombie != null && zombie.board == board && !zombie.isMindControlled
            && zombie.theZombieRow == thePlantRow && zombie.theStatus == (int)ZombieStatus.Flying
            && !zombie.IsAwaitingVisibleEntrance;
    }

    protected override GameObject SearchZombie()
    {
        if (board?.zombieArray == null) return null;
        foreach (GameObject unit in board.zombieArray)
        {
            if (unit != null && unit.TryGetComponent<Zombie>(out var zombie) && IsBeamTarget(zombie))
                return unit;
        }
        return null;
    }

    protected override Bullet Shoot1()
    {
        if (board?.zombieArray == null || GameAPP.theGameStatus != 0) return null;

        var targets = new List<Zombie>();
        foreach (GameObject unit in board.zombieArray)
        {
            if (unit != null && unit.TryGetComponent<Zombie>(out var zombie) && IsBeamTarget(zombie))
                targets.Add(zombie);
        }

        int damage = attackDamage;
        foreach (Zombie zombie in targets)
        {
            if (IsBeamTarget(zombie))
                zombie.TakeSourcedDamage(DamageType.Shieldless, damage, (MixData.PlantType)thePlantType);
        }

        GameAPP.PlaySound(80, 1f, 1f);
        return null;
    }
}
