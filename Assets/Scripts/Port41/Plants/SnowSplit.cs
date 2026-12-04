using BulletType = CreateBullet.BulletType;
using UnityEngine;

public class SnowSplit : SplitPea
{
    private const BulletType ExtremeSnowPea = (BulletType)97;

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    public override GameObject AnimShoot2() => Shoot2()?.gameObject;

    protected override int GetBulletType()
    {
        foreach (var p in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (p != null && p.thePlantType == (int)MixData.PlantType.IceBean)
                return (int)(ExtremeSnowPea);
        }
        return (int)(BulletType.SnowPea);
    }

    protected override Bullet Shoot1()
    {
        Vector3 pos = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        int bId = (int)GetBulletType();
        GameObject obj = Port41BulletHelper.SpawnBullet(pos.x + 0.1f, pos.y, thePlantRow, bId, 0, 20);
        GameAPP.PlaySound(68);
        return obj != null ? obj.GetComponent<Bullet>() : null;
    }

    protected override Bullet Shoot2()
    {
        int bId = (int)GetBulletType();
        GameObject first = ShootBackward(bId, 20);
        StartCoroutine(DelayedSecondRearShot(bId, 20));
        return first != null ? first.GetComponent<Bullet>() : null;
    }
}
