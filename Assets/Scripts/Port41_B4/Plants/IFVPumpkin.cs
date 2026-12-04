using UnityEngine;

public class IFVPumpkin : Pumpkin
{
    public bool temp;

    protected override void Start()
    {
        base.Start();
        GiveMagnetShield(this);
    }

    protected override void PlantUpdate()
    {
        if (temp && board != null)
        {
            Die();
            return;
        }
        base.PlantUpdate();
    }

    public static void GiveMagnetShield(Plant source)
    {
        if (source == null || source.board == null || !Lawnf.TravelAdvanced(AdvBuff.磁力护盾)) return;
        var connected = MagnetSystem.GetPlants(source);
        int shield = 30 * ThreeMagnetshroom.NetworkWeight(source.board, connected);
        foreach (Plant plant in connected)
            if (plant != null && plant.board == source.board && plant.thePlantHealth > 0)
                plant.GetShield(shield);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveOwner(this);
        if (temp && board != null && board == Board.Instance && GameAPP.theGameStatus == 0)
            Lawnf.SetDroppedCard(transform.position, MixData.PlantType.IFVStar);
    }
}
