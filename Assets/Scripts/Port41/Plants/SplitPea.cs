using System.Collections;
using UnityEngine;

public class SplitPea : PeaShooter
{

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null) shoot = Port41BulletHelper.FindChildRecursive(transform, "Shoot");
        if (shoot2 == null) shoot2 = Port41BulletHelper.FindChildRecursive(transform, "Shoot2");
    }

    protected override GameObject SearchZombie()
    {
        if (board == null || board.zombieArray == null) return null;
        float entrance = IOSDisplayAdapter.UsesLetterbox
            ? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f) : 9.2f;
        foreach (GameObject item in board.zombieArray)
        {
            if (item == null) continue;
            Zombie z = item.GetComponent<Zombie>();
            if (z != null && z.theZombieRow == thePlantRow
                && (z.shadow != null ? z.shadow.transform.position.x : z.transform.position.x) < entrance
                && SearchUniqueZombie(z))
            {
                return item;
            }
        }
        return null;
    }

    protected override GameObject FireShot()
    {
        if (thePlantType != (int)MixData.PlantType.SplitPea)
            return ShootForward(0, 20);

        return Shoot1()?.gameObject;
    }

    public virtual GameObject AnimShoot2()
    {
        if (thePlantType == (int)MixData.PlantType.SplitPea)
            return Shoot2()?.gameObject;

        GameObject first = ShootBackward(0, 20);
        StartCoroutine(DelayedSecondRearShot(0, 20));
        return first;
    }

    protected GameObject ShootForward(int bulletType, int damage)
    {
        Vector3 pos = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        GameObject obj = Port41BulletHelper.SpawnBullet(pos.x + 0.1f, pos.y, thePlantRow, bulletType, 0, damage);
        GameAPP.PlaySound(Random.Range(3, 5));
        return obj;
    }

    protected GameObject ShootBackward(int bulletType, int damage)
    {
        Vector3 pos = Port41BulletHelper.GetShootOrigin(transform, shoot2, new Vector3(-0.4f, 0.4f, 0f));
        bool classic = thePlantType == (int)MixData.PlantType.SplitPea;
        GameObject obj = Port41BulletHelper.SpawnBullet(pos.x - (classic ? 0f : 0.1f), pos.y, thePlantRow, bulletType,
            (int)BulletMoveWay.Split_left, damage);
        if (classic && obj != null && obj.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = damage;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        Port41BulletHelper.MakeSplitBounceLeft(obj);
        GameAPP.PlaySound(Random.Range(3, 5));
        return obj;
    }

    protected IEnumerator DelayedSecondRearShot(int bulletType, int damage)
    {
        yield return new WaitForSeconds(0.15f);
        if (this != null && gameObject != null && thePlantHealth > 0 && board != null)
        {
            ShootBackward(bulletType, damage);
        }
    }

    protected override Bullet Shoot1()
    {
        if (board == null) return null;
        if (thePlantType == (int)MixData.PlantType.SplitPea)
        {
            Shoot2();
            return base.Shoot1();
        }
        Vector3 pos = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        GameObject obj = Port41BulletHelper.SpawnBullet(pos.x + 0.1f, pos.y, thePlantRow, 0, 0, 20);
        if (obj == null) return null;
        Bullet b = obj.GetComponent<Bullet>();
        if (b != null)
        {
            b.Damage = Mathf.Max(20, attackDamage);
            b.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return b;
    }

    protected virtual Bullet Shoot2()
    {
        if (board == null) return null;
        GameObject obj = ShootBackward(GetBulletType(), attackDamage);
        return obj != null ? obj.GetComponent<Bullet>() : null;
    }
}
