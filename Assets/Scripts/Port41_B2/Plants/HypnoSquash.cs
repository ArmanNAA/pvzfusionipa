using System.Collections.Generic;
using UnityEngine;

public class HypnoSquash : Squash
{

    private readonly HashSet<Zombie> squashTargets = new HashSet<Zombie>();

    protected override void AttackZombie()
    {
        if (shadow == null || board == null) return;

        squashTargets.Clear();
        foreach (var hit in Physics2D.OverlapBoxAll(shadow.transform.position, new Vector2(1f, 3f), 0f,
            zombieLayer != 0 ? zombieLayer : ~0))
        {
            if (hit == null || !hit.TryGetComponent(out Zombie target) || target.board != board ||
                target.theZombieRow != thePlantRow || target.IsAwaitingVisibleEntrance ||
                !Lawnf.InLandStatus(target) || !IsThrowLandStatus(target) ||
                target.theStatus == (int)ZombieStatus.Bungi_wating || !squashTargets.Add(target))
                continue;

            target.SetMindControl();
            if (!target.isMindControlled)
                target.TakeSourcedDamage(DamageType.Squash, attackDamage, (MixData.PlantType)thePlantType);
        }
        squashTargets.Clear();

        GameAPP.PlaySound(63);
        ScreenShake.TriggerShake(0.05f);
    }
}
