using UnityEngine;

public class JackboxDoom : DoomShroom
{
    private bool detonated;

    public override void AnimExplode()
    {
        if (detonated || board == null) return;
        detonated = true;
        Die();
        board.boardAction.SetDoom(thePlantColumn, thePlantRow, true, damage: attackDamage,
            action: ExplodeAction, fromType: thePlantType);
    }

    private void ExplodeAction(Zombie victim)
    {
        if (victim == null || (victim.theStatus != (int)ZombieStatus.Dying && !victim.beforeDying)) return;
        Vector2 position = victim.Position + Vector2.up * .5f;
        var blast = board.boardAction.CreateConfiguredCherryBlast(position, victim.theZombieRow,
            CherryBombType.Normal, 1800, (MixData.PlantType)thePlantType);
        if (blast != null) blast.Detonate();
    }
}
