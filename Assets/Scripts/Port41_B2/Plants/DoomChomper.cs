using System.Collections;
using UnityEngine;

public class DoomChomper : Chomper
{

    protected override void Awake()
    {
        base.Awake();
        swallowMaxCountDown = 60f;
    }

    public override void BiteEvent()
    {
        base.BiteEvent();
        if (Lawnf.TravelAdvanced(12004))
            StartCoroutine(Explode());
    }

    protected override void ChompTarget(Zombie target)
    {
        base.ChompTarget(target);
        if (board == null) return;
        if (board.boardTag.rogueShooting)
            StartCoroutine(Explode());
        else if (thePlantColumn + 1 < board.columnNum)
            board.boardAction.SetDoom(thePlantColumn + 1, thePlantRow, true,
                damage: attackDamage, fromType: thePlantType);
    }

    private IEnumerator Explode()
    {
        int offset = 1;
        int count = this.GetAttributeCount() + 1;
        for (int i = 0; i < count && board != null; i++)
        {
            if (thePlantColumn + offset >= board.columnNum)
                offset = 1;
            board.boardAction.SetDoom(thePlantColumn + offset, thePlantRow, false,
                damage: attackDamage, fromType: thePlantType);
            offset++;
            yield return new WaitForSeconds(0.2f);
        }
    }
}
