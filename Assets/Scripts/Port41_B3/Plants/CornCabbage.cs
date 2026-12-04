using UnityEngine;

public class CornCabbage : Cornpult
{
    protected override int GetBulletType()
    {
        return 56;
    }

    protected override int GetBulletType2()
    {
        return 57;
    }

    protected override int GetButterDamage()
    {
        return 60;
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
            PotEffects.CornPotEffect(this);
        }
        Recover(20);
    }
}
