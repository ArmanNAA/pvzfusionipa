using UnityEngine;

public class GarlicCorn : Cornpult
{
    protected override int GetBulletType()
    {
        return 61;
    }

    protected override int GetBulletType2()
    {
        return 62;
    }

    protected override int GetButterDamage()
    {
        return 60;
    }
}
