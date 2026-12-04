using UnityEngine;

public class LanternBlover : Blover
{
    private bool lightApplied;

    public override void AnimBlow()
    {
        base.AnimBlow();
        if (lightApplied || board == null) return;

        lightApplied = true;
        board.TempAddLightLevel(30f);
    }
}
