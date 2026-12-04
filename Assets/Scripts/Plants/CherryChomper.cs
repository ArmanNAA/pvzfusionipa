using UnityEngine;

public class CherryChomper : Chomper
{
    protected override void Chomp(Zombie target)
    {
        target.Die(2);
        StartChewing();
        Vector2 position = transform.position + new Vector3(1.5f, 0.5f, 0f);
        board?.boardAction?.CreateCherryExplode(position, thePlantRow, damage: attackDamage, fromType: thePlantType);
    }
}
