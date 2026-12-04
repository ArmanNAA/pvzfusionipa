using UnityEngine;

public class AirThreePeater : ThreePeater
{
    protected override void Awake()
    {
        base.Awake();
        isFly = true;
        if (shoot == null)
            shoot = transform.Find("headPos2/Shoot") ?? Port41BulletHelper.FindChildRecursive(transform, "Shoot");
    }

    protected override void Start()
    {
        base.Start();
        if (GetComponent<ThreePeaterLaneFlight>() == null)
            gameObject.AddComponent<ThreePeaterLaneFlight>();
    }

    private Vector3 GetMuzzlePosition()
    {
        Transform tr = shoot != null ? shoot : (transform.Find("headPos2/Shoot") ?? transform);
        return tr.position;
    }

    private Bullet SpawnAirPea(Vector3 origin, int row, BulletMoveWay moveWay)
    {
        GameObject obj = CreateBullet.Instance.SetBullet(origin.x, origin.y, row, GetBulletType(), (int)moveWay);
        if (obj == null || !obj.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;
        bullet.FreeAim = true;
        return bullet;
    }

    private void ExtraAirBullet()
    {
        if (board == null || thePlantHealth <= 0 || CreateBullet.Instance == null) return;
        Vector3 pos = GetMuzzlePosition();
        SpawnAirPea(new Vector3(pos.x + 0.1f, pos.y, pos.z), thePlantRow, BulletMoveWay.MoveRight_threePeater);
    }

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;
        Vector3 pos = GetMuzzlePosition();
        Vector3 origin = new Vector3(pos.x + 0.1f, pos.y, pos.z);
        int row = thePlantRow;

        Bullet center = SpawnAirPea(origin, row, BulletMoveWay.MoveRight_threePeater);
        GameAPP.PlaySound(Random.Range(3, 5));

        if (board.roadNum <= 1)
        {
            Invoke(nameof(ExtraAirBullet), 0.2f);
            return center;
        }
        if (row == 0)
        {
            SpawnAirPea(origin, row + 1, BulletMoveWay.Free);
            Invoke(nameof(ExtraAirBullet), 0.2f);
            return center;
        }
        if (row == board.roadNum - 1)
        {
            SpawnAirPea(origin, row - 1, BulletMoveWay.Fly);
            Invoke(nameof(ExtraAirBullet), 0.2f);
            return center;
        }

        SpawnAirPea(origin, row + 1, BulletMoveWay.Free);
        SpawnAirPea(origin, row - 1, BulletMoveWay.Fly);
        return center;
    }
}
