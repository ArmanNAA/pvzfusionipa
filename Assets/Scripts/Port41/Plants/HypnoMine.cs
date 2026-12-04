using UnityEngine;

public class HypnoMine : PotatoMine
{
    protected override void BombEffect()
    {
        Vector3 origin = shadow.transform.position;
        foreach (var contact in Physics2D.OverlapCircleAll(origin, 1f, zombieLayer))
        {
            if (!contact.TryGetComponent(out Zombie target) || target.board != board
                || target.theZombieRow != thePlantRow || target.isMindControlled
                || target.theStatus is (int)ZombieStatus.Flying or (int)ZombieStatus.Imp_fly)
                continue;

            target.SetMindControl();
            if (!target.isMindControlled)
                target.TakeSourcedDamage(DamageType.MaxDamage, attackDamage, (MixData.PlantType)thePlantType);
        }
    }
}
