using UnityEngine;

public class CornMelon : Cornpult
{
    protected override int GetBulletType()
    {
        return 66;
    }

    protected override int GetBulletType2()
    {
        return 67;
    }

    protected override int GetButterDamage()
    {
        return 160;
    }

    public override void OnCreate(int theColumn, int theRow)
    {
        PotEffects.CabbagePotEffect(this);
        PotEffects.CornPotEffect(this);
    }

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        if (board != null)
        {
            PotEffects.CabbagePotEffect(this);
            PotEffects.MelonPotEffect(this);
        }
        Recover(20);
    }
}
