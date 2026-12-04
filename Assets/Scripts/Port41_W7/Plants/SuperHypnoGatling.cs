using UnityEngine;

public class SuperHypnoGatling : SuperSnowGatling
{


    protected override int GetBulletType() => 153;

    protected override GameObject FireShot() => FireGatlingNormalShot();
}
