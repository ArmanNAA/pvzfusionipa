using UnityEngine;

public class CherrySquash : Squash
{

    protected override void Awake()
    {
        base.Awake();
        range = new Vector2(5f, 3f);
    }

    protected override void AttackZombie()
    {
        base.AttackZombie();
        if (board == null) return;
        Vector2 position = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        board.boardAction.CreateConfiguredCherryBlast(position + Vector2.down * 0.5f, thePlantRow,
            CherryBombType.Normal, attackDamage, (MixData.PlantType)thePlantType)?.Detonate();
    }
}
