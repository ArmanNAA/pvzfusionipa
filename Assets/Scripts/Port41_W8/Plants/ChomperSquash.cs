using UnityEngine;

public class ChomperSquash : Squash
{
    private bool swallowed;

    protected override void Start()
    {
        base.Start();
        range = new Vector2(4f, 4f);
    }

    protected override bool CanJumpAt(Zombie target) => target.Column > thePlantColumn;

    protected override void ActionOnZombie(Zombie target, int damage)
    {
        if (swallowed || TypeMgr.IsGargantuar(target.theZombieType))
        {
            base.ActionOnZombie(target, damage);
            return;
        }
        target.Die(2);
        GameAPP.PlaySound(49);
        swallowed = true;
    }

    public override void Die(int reason = 0)
    {
        if (swallowed && reason != (int)DieReason.ByShovel && board != null && thePlantColumn < board.columnNum - 1)
        {
            swallowed = false;
            int column = board.SceneLayout?.NearestColumn(shadow.transform.position.x)
                ?? Lawnf.GetColumnFromX(shadow.transform.position.x);
            CreatePlant.Instance?.SetPlant(column, thePlantRow, thePlantType);
        }
        base.Die(reason);
    }
}
