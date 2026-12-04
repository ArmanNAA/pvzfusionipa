using UnityEngine;

public class SilverThreePeater : ThreePeater
{
    protected override void Awake()
    {
        base.Awake();
        if (shoot == null)
            shoot = transform.Find("headPos2/Shoot") ?? Port41BulletHelper.FindChildRecursive(transform, "Shoot");
    }

    protected virtual void ConfigureThreePeaterBullet(Bullet bullet)
    {
        if (bullet == null) return;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;
        TierTwoBulletAppearance.Apply(bullet, "Silver");
    }

    private Vector3 GetMuzzlePosition()
    {
        Transform tr = shoot != null ? shoot : (transform.Find("headPos2/Shoot") ?? transform);
        return tr.position;
    }

    private Bullet SpawnLaneBullet(Vector3 origin, int row, BulletMoveWay moveWay)
    {
        GameObject obj = CreateBullet.Instance.SetBullet(origin.x, origin.y, row, GetBulletType(), (int)moveWay);
        if (obj == null || !obj.TryGetComponent<Bullet>(out var bullet)) return null;
        ConfigureThreePeaterBullet(bullet);
        return bullet;
    }

    private void ExtraSilverBullet()
    {
        if (board == null || thePlantHealth <= 0 || CreateBullet.Instance == null) return;
        Vector3 pos = GetMuzzlePosition();
        SpawnLaneBullet(new Vector3(pos.x + 0.1f, pos.y, pos.z), thePlantRow, BulletMoveWay.MoveRight);
    }

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;
        Vector3 pos = GetMuzzlePosition();
        float x = pos.x + 0.1f;
        float y = pos.y;
        Vector3 origin = new Vector3(x, y, pos.z);
        int row = thePlantRow;

        Bullet center = SpawnLaneBullet(origin, row, BulletMoveWay.MoveRight);
        GameAPP.PlaySound(Random.Range(3, 5));

        if (board.roadNum <= 1)
        {
            Invoke(nameof(ExtraSilverBullet), 0.2f);
            return center;
        }
        if (row == 0)
        {
            SpawnLaneBullet(origin, row + 1, BulletMoveWay.Free);
            Invoke(nameof(ExtraSilverBullet), 0.2f);
            return center;
        }
        if (row == board.roadNum - 1)
        {
            SpawnLaneBullet(origin, row - 1, BulletMoveWay.Fly);
            Invoke(nameof(ExtraSilverBullet), 0.2f);
            return center;
        }

        SpawnLaneBullet(origin, row + 1, BulletMoveWay.Free);
        SpawnLaneBullet(origin, row - 1, BulletMoveWay.Fly);
        return center;
    }
}
