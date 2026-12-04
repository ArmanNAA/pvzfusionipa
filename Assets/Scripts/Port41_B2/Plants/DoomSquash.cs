using UnityEngine;

public class DoomSquash : Squash
{

    protected override void Awake()
    {
        base.Awake();
        range = new Vector2(5f, 3f);
    }

    protected override void AttackZombie()
    {
        base.AttackZombie();
        if (board == null || board != Board.Instance) return;

        Vector2 landing = shadow != null ? shadow.transform.position : transform.position;
        int column = board.SceneLayout?.NearestColumn(landing.x) ?? Lawnf.GetColumnFromX(landing.x);
        new BoardAction(board).SetDoom(column, thePlantRow, true, damage: attackDamage, fromType: thePlantType);
    }
}
