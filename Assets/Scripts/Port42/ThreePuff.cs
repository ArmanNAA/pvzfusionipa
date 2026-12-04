using UnityEngine;

public class ThreePuff : Shooter
{
    private const float spreadInterval = 1f;
    private const float spreadChance = 0.01f;

    private Transform middleShoot;
    private Transform upperShoot;
    private float spreadCountdown = spreadInterval;

    protected override void Awake()
    {
        base.Awake();
        middleShoot = transform.Find("PuffShroom_head/ShootMiddle") ?? Port41BulletHelper.FindChildRecursive(transform, "ShootMiddle");
        upperShoot = transform.Find("PuffShroom_head/ShootUpper") ?? Port41BulletHelper.FindChildRecursive(transform, "ShootUpper");
    }

    protected override Bullet Shoot1()
    {
        Bullet first = ShootPea(shoot);
        ShootPea(middleShoot);
        ShootPea(upperShoot);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return first;
    }

    private Bullet ShootPea(Transform muzzle)
    {
        if (muzzle == null || board == null || CreateBullet.Instance == null) return null;
        Vector3 pos = muzzle.position;
        GameObject obj = CreateBullet.Instance.SetBullet(pos.x + 0.1f, pos.y, thePlantRow, (int)CreateBullet.BulletType.PuffPea, (int)BulletMoveWay.MoveRight);
        if (obj == null || !obj.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;
        return bullet;
    }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
        if (isCrashed || board == null || board.isScaredyDream) return;

        spreadCountdown -= dt;
        while (spreadCountdown <= 0f)
        {
            spreadCountdown += spreadInterval;
            if (Random.value < spreadChance)
                Spread();
        }
    }

    private void Spread()
    {
        if (board == null || board.roadNum < 2 || CreatePlant.Instance == null) return;

        int rowOffset;
        if (thePlantRow == 0)
            rowOffset = 1;
        else if (thePlantRow == board.roadNum - 1)
            rowOffset = -1;
        else
            rowOffset = Random.Range(0, 2) == 0 ? -1 : 1;

        int targetRow = thePlantRow + rowOffset;
        if (CreatePlant.Instance.CheckBox(thePlantColumn, targetRow, thePlantType))
            CreatePlant.Instance.SetPlant(thePlantColumn, targetRow, thePlantType, isFreeSet: true);
    }
}
