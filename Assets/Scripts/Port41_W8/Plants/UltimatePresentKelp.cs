using UnityEngine;

public class UltimatePresentKelp : ThreePeater
{
    private const int GoldSquashKelpType = 115;
    private float travelPointsSpeed;

    protected override void Start()
    {
        base.Start();
        if (board == null) return;

        if (board.GetBoxType(thePlantColumn, thePlantRow) == BoxType.Water)
        {
            Lawnf.SetDroppedCard(transform.position + Vector3.up * 0.5f, thePlantType);
            Die();
            return;
        }

        if (Lawnf.TravelUltimate(28))
            travelPointsSpeed = board.thePoints / 100000f;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0) return;

        var grid = board.gridSystem?.GetGrid(thePlantColumn, thePlantRow);
        if (grid != null)
            ModifySpeed(PlantSpeedAdder.Self, travelPointsSpeed + 0.25f * Mathf.Min(grid.WaterLevel, 1));
    }

    protected override GameObject FireShot()
    {
        var bullet = Shoot1();
        return bullet != null ? bullet.gameObject : null;
    }

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;

        SpawnGoldZombie();
        var origin = GetMuzzlePosition();
        var bullet = SpawnKelp(origin, thePlantRow, 0);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);

        int rowCount = board.roadNum;
        if (thePlantRow > 0)
            SpawnKelp(origin, thePlantRow - 1, 4);
        if (thePlantRow < rowCount - 1)
            SpawnKelp(origin, thePlantRow + 1, 5);
        if (thePlantRow == 0 || thePlantRow == rowCount - 1)
            Invoke(nameof(ExtraKelp), 0.2f);
        return bullet;
    }

    private Vector2 GetMuzzlePosition()
    {
        var muzzle = Port41BulletHelper.GetShootOrigin(
            transform, shoot, new Vector3(0.45f, 0.35f, 0f));
        return (Vector2)muzzle + Vector2.right * 0.1f;
    }

    private void ExtraKelp()
    {
        if (board != null && thePlantHealth > 0 && GameAPP.theGameStatus == 0)
            SpawnKelp(GetMuzzlePosition(), thePlantRow, 0);
    }

    private Bullet SpawnKelp(Vector2 position, int row, int movingWay)
    {
        if (GameAPP.bulletPrefab[GoldSquashKelpType] == null) return null;
        var projectile = Port41BulletHelper.SpawnBullet(
            position.x, position.y, row, GoldSquashKelpType, movingWay, attackDamage);
        if (projectile == null || !projectile.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        return bullet;
    }

    private void SpawnGoldZombie()
    {
        var factory = CreateZombie.Instance;
        if (factory == null) return;

        float x = transform.position.x - 0.5f;
        var unit = factory.SetZombie(0, thePlantRow, (int)ZombieType.DollGold, x);
        if (unit == null || !unit.TryGetComponent<Zombie>(out var zombie)) return;

        board.SetHealthInTravel(zombie);
        zombie.SetGold();
        float spawnedAt = Time.time;
        zombie.onDeath += dead =>
        {
            if (this != null && board == dead.board && Time.time - spawnedAt <= 10f)
                OnZombieDeath(dead);
        };

        CreateParticle.SetParticle(11, transform.position + new Vector3(-0.5f, 0.7f), thePlantRow);
    }

    private void OnZombieDeath(Zombie zombie)
    {
        Vector2 origin = zombie.transform.position + Vector3.up * 0.7f;
        for (int i = 0; i < 3; i++)
        {
            var offset = new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f));
            SpawnKelp(origin + offset, zombie.theZombieRow, 0);
        }
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
}
