using System.Collections.Generic;
using UnityEngine;

public class WaterAloes : Thrower
{
    private const int WaterProjectile = 132;
    private const int IceBlockProjectile = 133;
    private int iceShots;
    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        if (board == null || Board.Instance != board) return null;
        int projectile = iceShots > 0 ? IceBlockProjectile : WaterProjectile;
        if (GameAPP.bulletPrefab[projectile] == null) return null;

        Transform shoot = transform.Find("Shoot") ?? transform.Find("shoot");
        Vector3 position = shoot != null ? shoot.position : transform.position + new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f);
        Zombie target = FindNearestZombieInRange(14f, false) ?? FindNearestZombieInRange(16f, true);
        GameObject shot = Port41BulletHelper.SpawnLobbedBullet(position.x, position.y, thePlantRow,
            target != null ? target.gameObject : null, projectile, attackDamage, 1.8f, 0.75f);
        if (shot == null) return null;

        if (shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.parentPlant = gameObject;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        if (projectile == IceBlockProjectile)
        {
            iceShots--;
            AdvantureMission.TryAddCount(AdvantureLevel.Snow5);
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return shot;
    }

    protected override GameObject FireShot() => FirePortBullet();

    public override void InfluenceByIceShroom()
    {
        iceShots += 14;
        Recover(100);
        theFreezeCountDown = 0f;
    }
    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
}
