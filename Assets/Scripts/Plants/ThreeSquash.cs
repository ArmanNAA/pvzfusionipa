using UnityEngine;

public class ThreeSquash : ThreePeater
{
    protected override GameObject FireShot()
    {
        Bullet shot = Shoot1();
        return shot != null ? shot.gameObject : null;
    }

    protected override Bullet Shoot1()
    {
        Transform muzzle = transform.Find("headPos2/Shoot");
        if (board == null || CreateBullet.Instance == null || muzzle == null) return null;

        Vector3 position = muzzle.position + Vector3.right * 0.1f;
        int row = thePlantRow;
        Bullet center = SpawnSquash(position, row, BulletMoveWay.MoveRight, assignDamage: true);
        GameAPP.PlaySound(Random.Range(3, 5));
        if (Lawnf.EveBalaced())
        {
            SpawnSquash(position + Vector3.up * 0.3f, row, BulletMoveWay.MoveRight, assignDamage: false);
            SpawnSquash(position - Vector3.up * 0.3f, row, BulletMoveWay.MoveRight, assignDamage: false);
            return center;
        }

        if (row + 1 < board.roadNum)
            SpawnSquash(position, row + 1, BulletMoveWay.MoveRight_threePeater, assignDamage: true);
        if (row > 0)
            SpawnSquash(position, row - 1, BulletMoveWay.MoveRight_threePeater, assignDamage: true);
        if (row == 0 || row == board.roadNum - 1)
            Invoke(nameof(ExtraBullet), 0.2f);
        return center;
    }

    private void ExtraBullet()
    {
        Transform muzzle = transform.Find("headPos2/Shoot");
        if (CreateBullet.Instance != null && muzzle != null)
            SpawnSquash(muzzle.position + Vector3.right * 0.1f, thePlantRow, BulletMoveWay.MoveRight, assignDamage: true);
    }

    private Bullet SpawnSquash(Vector3 position, int row, BulletMoveWay movement, bool assignDamage)
    {
        GameObject shot = CreateBullet.Instance.SetBullet(position.x, position.y, row, (int)CreateBullet.BulletType.Squash, (int)movement);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
        if (assignDamage)
        {
            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        return bullet;
    }
}
