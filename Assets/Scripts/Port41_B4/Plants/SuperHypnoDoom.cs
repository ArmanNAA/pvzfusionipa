using UnityEngine;

public class SuperHypnoDoom : DoomShroom
{
    private bool detonated;

    public override void AnimExplode()
    {
        if (detonated || board == null) return;
        detonated = true;
        float x = shadow.transform.position.x;
        Die();
        board.boardAction.SetDoom(thePlantColumn, thePlantRow, true, damage: attackDamage,
            fromType: thePlantType, action: Effect);
        board.createZombie.SetZombieWithMindControl(0, thePlantRow, 43, x);
    }

    protected virtual void Effect(Zombie zombie)
    {
        if (zombie.CurrentAllHealth < zombie.TotalAllHealth / 2 ||
            zombie.isDoom && zombie.CurrentAllHealth < zombie.TotalAllHealth * 3 / 4)
            zombie.SetMindControl();
        zombie.isDoom = true;
        zombie.doomWithPit = false;
        zombie.SetColor(zombie.gameObject, zombie.isMindControlled ? 4 : 0);
    }
}
