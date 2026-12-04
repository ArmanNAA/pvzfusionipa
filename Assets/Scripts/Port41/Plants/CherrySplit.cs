using UnityEngine;

public class CherrySplit : SplitPea
{
    protected override GameObject FireShot()
    {
        return ShootForward(1, 40);
    }

    public override GameObject AnimShoot2()
    {
        GameObject first = ShootBackward(1, 40);
        StartCoroutine(DelayedSecondRearShot(1, 40));
        return first;
    }

    protected override Bullet Shoot1()
    {
        if (board == null) return null;
        Vector3 pos = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        GameObject obj = Port41BulletHelper.SpawnBullet(pos.x + 0.1f, pos.y, thePlantRow, 1, 0, 40);
        if (obj == null) return null;
        Bullet b = obj.GetComponent<Bullet>();
        if (b != null)
        {
            b.Damage = Mathf.Max(40, attackDamage);
            b.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return b;
    }

    protected override Bullet Shoot2()
    {
        if (board == null) return null;
        Vector3 pos = Port41BulletHelper.GetShootOrigin(transform, shoot2, new Vector3(-0.4f, 0.4f, 0f));
        GameObject first = Port41BulletHelper.SpawnBullet(pos.x - 0.1f, pos.y, thePlantRow, 1, -1, 40);
        Port41BulletHelper.MakeSplitBounceLeft(first);
        Bullet b = first != null ? first.GetComponent<Bullet>() : null;
        if (b != null)
        {
            b.Damage = Mathf.Max(40, attackDamage);
            b.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        StartCoroutine(DelayedSecondRearShot(1, 40));
        return b;
    }
}
