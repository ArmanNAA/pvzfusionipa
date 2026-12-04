using UnityEngine;

public class SunSeaShroom : Producer
{
    private int growLevel;

    protected override void Start()
    {
        base.Start();
        attributeCountdown = 20f;
    }

    public override void AttributeEvent()
    {
        if (growLevel >= 2) return;

        Grow();
        if (growLevel == 1) attributeCountdown = 40f;
    }

    public void Grow()
    {
        if (growLevel >= 2) return;

        growLevel++;
        if (anim != null) anim.SetTrigger("grow");
        GameAPP.PlaySound((int)SoundType.PlantGrow, 0.5f, 1f);
    }

    protected override void ProduceSun()
    {
        if (board == null || board != Board.Instance || board.isIZ || thePlantHealth <= 0) return;

        var coinType = growLevel switch
        {
            0 => ItemType.SmallSun,
            1 => ItemType.NormalSun,
            _ => ItemType.BigSun
        };
        CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, (int)coinType, 0);
        GameAPP.PlaySound(Random.Range(3, 5), 0.3f);
    }
}
