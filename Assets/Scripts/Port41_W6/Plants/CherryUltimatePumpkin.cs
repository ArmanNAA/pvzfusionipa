using UnityEngine;

public class CherryUltimatePumpkin : UltimatePumpkin
{
    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        this.SetAttributeCountdown(GetGenerationInterval());
    }

    public override GameObject GetFly()
    {
        GameObject res = Resources.Load<GameObject>("plants/pumpkin/cherryultimatepumpkin/CherryFly");
        return res != null ? res : fly != null && fly.TryGetComponent<CherryLittleFly>(out _) ? fly : null;
    }
}
