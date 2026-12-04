using UnityEngine;

public class SunCaltrop : Caltrop
{

    protected override void AnimAttack()
    {
        base.AnimAttack();
        CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.LittleSun, 0);
    }
}
