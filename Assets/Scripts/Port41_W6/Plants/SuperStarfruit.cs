using UnityEngine;

public class SuperStarfruit : LanternStarFruit
{
    protected override int GetBulletType() => this.GetLightLevel() > 0 ? 48 : 39;

    protected override void OnUpdate()
    {
        if (this.GetLightLevel() >= 4 && board.bigStarActiveCountDown <= 0f)
            board.ActiveCreateMeteorite();
    }

    protected override GameObject SetBullet(Vector3 origin, Vector2 direction, int bulletType, int damage)
    {
        int magnetCount = ThreeMagnetshroom.NetworkWeight(board, MagnetSystem.GetPlants(this));
        int boosted = (int)(damage * Mathf.Min(2f, 1f + magnetCount * .05f));
        var obj = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, bulletType, -1, boosted);
        if (obj != null && obj.TryGetComponent<Bullet_star>(out var bullet))
        {
            bullet.fromType = (MixData.PlantType)thePlantType;
            bullet.parentPlant = gameObject;
            bullet.BeginLanternShot(direction, direction.x < -.8f, this.GetLightLevel() >= 3
                ? BulletStatus.Lanternstar_advanced : BulletStatus.Default);
        }
        return obj;
    }
}
