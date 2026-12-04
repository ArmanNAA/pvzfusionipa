using UnityEngine;

public class BloverPumpkin : Pumpkin
{
    protected override void Start()
    {
        base.Start();
        SetAttributeCountdown(30f);
    }

    public override void AttributeEvent()
    {
        if (board == null || board.createPlant == null || GameAPP.theGameStatus != 0) return;
        SetAttributeCountdown(30f);
        for (int column = thePlantColumn; column < board.columnNum; column++)
        {
            GameObject summoned = board.createPlant.SetPlant(column, thePlantRow, 22);
            if (summoned == null) continue;

            Plant blover = summoned.GetComponent<Plant>();
            Vector3 position = blover != null && blover.shadow != null
                ? blover.shadow.transform.position : summoned.transform.position;
            ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, position + Vector3.up * 0.5f, thePlantRow);
            break;
        }
    }
}
