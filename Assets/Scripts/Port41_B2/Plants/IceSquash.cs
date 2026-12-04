using System.Collections.Generic;
using UnityEngine;

public class IceSquash : Squash
{

    protected override void AttackZombie()
    {
        base.AttackZombie();
        if (board == null || board != Board.Instance) return;

        Vector2 center = shadow != null ? shadow.transform.position : transform.position;
        CreateParticle.SetParticle(ParticleType.ProtalPeaSplat, center, board.VisualRow(thePlantRow));

        var seen = new HashSet<Zombie>();
        foreach (var contact in Physics2D.OverlapCircleAll(center, 2.5f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(contact, out var target) || target.board != board
                || target.isMindControlled || target.IsAwaitingVisibleEntrance
                || Mathf.Abs(target.theZombieRow - thePlantRow) > 1 || !Lawnf.InPcLandStatus(target.theStatus)
                || !seen.Add(target))
                continue;

            target.TakeSourcedDamage(DamageType.MaxDamage, attackDamage / 3, (MixData.PlantType)thePlantType);
            target.SetFreeze(4f, 0);
        }
    }
}
