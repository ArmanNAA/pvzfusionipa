using UnityEngine;

public class DoomThreePeater : ThreePeater
{
    private int _volleyCount;

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;
        _volleyCount++;
        Vector3 position = GetLaunchPosition();
        Bullet shot = SpawnDoomPea(position, thePlantRow, 0);
        GameAPP.PlaySound(Random.Range(3, 5));
        if (thePlantRow > 0) SpawnDoomPea(position, thePlantRow - 1, (int)BulletMoveWay.MoveRight_threePeater);
        if (thePlantRow < board.roadNum - 1) SpawnDoomPea(position, thePlantRow + 1, (int)BulletMoveWay.MoveRight_threePeater);
        if (thePlantRow == 0 || thePlantRow == board.roadNum - 1)
            Invoke(nameof(ExtraBullet), 0.2f);
        return shot;
    }

    protected virtual void ExtraBullet()
    {
        if (board == null || CreateBullet.Instance == null || thePlantHealth <= 0) return;
        SpawnDoomPea(GetLaunchPosition(), thePlantRow, 0);
    }

    private Vector3 GetLaunchPosition()
    {
        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        position.x += 0.1f;
        return position;
    }

    private Bullet SpawnDoomPea(Vector3 position, int row, int moveWay)
    {
        bool large = _volleyCount % 7 == 0;
        GameObject shot = CreateBullet.Instance.SetBullet(position.x, position.y, row, large ? 126 : 123, moveWay);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = large ? attackDamage * 3 : attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        return bullet;
    }
}
