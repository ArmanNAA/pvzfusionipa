using UnityEngine;

public class SunThreePeater : ThreePeater
{
    private int sunShotCount;

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null)
            shoot = transform.Find("headPos2/Shoot") ?? Port41BulletHelper.FindChildRecursive(transform, "Shoot");
    }

    protected override int GetBulletType() => (int)CreateBullet.BulletType.SmallSun;

    protected override void PlantShootUpdate()
    {
        RefreshSunBonuses();
        base.PlantShootUpdate();
    }

    private void RefreshSunBonuses()
    {
        if (board == null) return;

        float speedBonus = board.theSun < 500 ? 0.4f : 0f;
        ModifySpeed(PlantSpeedAdder.Self, speedBonus);

        float damageBonus = board.theSun > 500 ? 2f : 0f;
        ModifyDamage(PlantDamageAdder.Self, damageBonus, false);
    }

    protected virtual void ConfigureThreePeaterBullet(Bullet bullet)
    {
        if (bullet == null) return;
        RefreshSunBonuses();
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;

        bool dropsSun = ++sunShotCount >= Random.Range(2, 5);
        if (dropsSun) sunShotCount = 0;
        if (bullet is SmallSun smallSun)
            smallSun.ConfigureTowerShot(dropsSun);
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

    private void ExtraSunBullet()
    {
        if (board == null || thePlantHealth <= 0 || CreateBullet.Instance == null) return;
        Vector3 pos = GetMuzzlePosition();
        SpawnLaneBullet(new Vector3(pos.x + 0.1f, pos.y, pos.z), thePlantRow, BulletMoveWay.MoveRight);
    }

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;
        RefreshSunBonuses();

        Vector3 pos = GetMuzzlePosition();
        Vector3 origin = new Vector3(pos.x + 0.1f, pos.y, pos.z);
        int row = thePlantRow;

        Bullet center = SpawnLaneBullet(origin, row, BulletMoveWay.MoveRight);
        GameAPP.PlaySound(Random.Range(3, 5));

        if (board.roadNum <= 1)
        {
            Invoke(nameof(ExtraSunBullet), 0.2f);
            return center;
        }
        if (row == 0)
        {
            SpawnLaneBullet(origin, row + 1, BulletMoveWay.Free);
            Invoke(nameof(ExtraSunBullet), 0.2f);
            return center;
        }
        if (row == board.roadNum - 1)
        {
            SpawnLaneBullet(origin, row - 1, BulletMoveWay.Fly);
            Invoke(nameof(ExtraSunBullet), 0.2f);
            return center;
        }

        SpawnLaneBullet(origin, row + 1, BulletMoveWay.Free);
        SpawnLaneBullet(origin, row - 1, BulletMoveWay.Fly);
        return center;
    }
}
