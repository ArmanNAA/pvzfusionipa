using UnityEngine;

public class LotusBamboo : Bamboo
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 1.5f;
    }

    private int NearCount()
    {
        int count = 0;
        if (HasBamboo(thePlantColumn - 1, thePlantRow)) count++;
        if (HasBamboo(thePlantColumn + 1, thePlantRow)) count++;
        if (HasBamboo(thePlantColumn, thePlantRow - 1)) count++;
        if (HasBamboo(thePlantColumn, thePlantRow + 1)) count++;
        return count;
    }

    private static bool HasBamboo(int c, int r) => Lawnf.Get1x1Plants(c, r).Exists(p => p is Bamboo);

    public override void AttributeEvent()
    {
        Recover(40 * (1 + NearCount()));
        attributeCountdown = 1.5f;
    }

    public void Charge() => Recover(50);

    protected override void CrashWithZombie(Zombie zombie, float multiplier)
        => base.CrashWithZombie(zombie, multiplier + .3f * NearCount());
}
