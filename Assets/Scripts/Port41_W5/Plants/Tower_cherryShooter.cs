using System.Collections.Generic;
using UnityEngine;

public class Tower_cherryShooter : TowerPlant
{
    public float attackTimer;
    public float attackInterval;

    protected float _portAttackTimer;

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
    }

    public override void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        switch (towerUpgradeType)
        {
            case TowerUpgradeType.Upgraded:
                AddDamage(0.5f);
                break;
            case TowerUpgradeType.BranchA:
                AddDamage(1f);
                break;
            case TowerUpgradeType.BranchB:
                SetSpeed(attackSpeed + 2f);
                break;
        }
        base.Upgrade(towerUpgradeType);
    }

    public override void Upgrade() => Upgrade(TowerUpgradeType.Upgraded);

    private Vector3 GetShootPosition()
    {
        Transform shoot = transform.Find("Shoot") ?? transform.Find("shoot");
        return shoot != null ? shoot.position : transform.position + new Vector3(0.45f, 0.35f, 0f);
    }

    private GameObject SpawnCherry(Vector3 position, int moveWay, int damage)
    {
        GameObject projectile = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow,
            (int)CreateBullet.BulletType.SuperCherry, moveWay, damage);
        if (projectile != null && projectile.TryGetComponent<Bullet_superCherry>(out var cherry))
        {
            cherry.fromType = (MixData.PlantType)thePlantType;
            cherry.rogueStatus = upgradeType == TowerUpgradeType.BranchA ? 3 : 0;
        }
        return projectile;
    }

    public override void AnimShoot()
    {
        if (board == null) return;
        SpawnCherry(GetShootPosition(), (int)TowardsMoveWay, Damage);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }
}
