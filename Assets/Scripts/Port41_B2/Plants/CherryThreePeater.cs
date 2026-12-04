using UnityEngine;

public class CherryThreePeater : ThreePeater
{

    protected override GameObject FireShot()
    {
        if (board == null || CreateBullet.Instance == null) return null;
        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        position.x += 0.1f;
        GameObject shot = SpawnCherryPea(position, thePlantRow, 0);
        GameAPP.PlaySound(Random.Range(3, 5));
        if (thePlantRow > 0) SpawnCherryPea(position, thePlantRow - 1, 4);
        if (thePlantRow < board.roadNum - 1) SpawnCherryPea(position, thePlantRow + 1, 5);
        if (thePlantRow == 0 || thePlantRow == board.roadNum - 1)
            Invoke(nameof(ExtraCherryPea), 0.2f);
        return shot;
    }

    private void ExtraCherryPea()
    {
        if (board == null || CreateBullet.Instance == null || thePlantHealth <= 0) return;
        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        position.x += 0.1f;
        SpawnCherryPea(position, thePlantRow, 0);
    }

    private GameObject SpawnCherryPea(Vector3 position, int row, int moveWay)
    {
        GameObject shot = CreateBullet.Instance.SetBullet(position.x, position.y, row, 178, moveWay);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        return shot;
    }
}
