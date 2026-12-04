using GameLevel.RogueShooting;
using UnityEngine;
using UnityEngine.Scripting;

public class LunarMower : SolarMower
{
    private const float BaseRecoveryPercent = 30f;
    private const float RecoveryShield = 1000f;
    private const int LunarEssenceType = 247;
    private const float LunarEssenceHeight = 5f;

    protected override int ShotType => (int)CreateBullet.BulletType.SnowPea;
    protected override bool IsReactorLane(Board lawn) => true;
    protected override float ReactorInterval => 10f;

    [Preserve]
    protected override void AnimShoot()
    {
        var lawn = Lawn != null ? Lawn : board;
        if (GameAPP.theGameStatus != 0 || lawn == null || lawn != Board.Instance || !isActiveAndEnabled || IsRetiring)
            return;

        if (lawn.boardTag.rogueShooting)
        {
            FireReactor(lawn);
            return;
        }

        if (!lawn.TryGetComponent<CreateBullet>(out var factory))
            return;
        Vector3 position = transform.position + Vector3.up * 0.35f;
        int damage = Lawnf.TravelAdvanced(2010) ? Lawnf.MultiplyPercent(80, 150f) : 80;
        var shot = factory.SetBullet(position.x + 0.3f, position.y, theMowerRow, ShotType, 0);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.theBulletDamage = damage;
            bullet.cold = true;
        }
        GameAPP.PlaySound(3);
    }

    private static void FireReactor(Board lawn)
    {
        bool fullRecovery = Lawnf.TravelAdvanced(AdvBuff.Shooting_明月2);
        bool grantShield = Lawnf.TravelAdvanced(AdvBuff.Shooting_明月3);
        CreateBullet factory = Lawnf.TravelAdvanced(AdvBuff.Shooting_明月Max)
            ? lawn.GetComponent<CreateBullet>()
            : null;
        int damage = factory != null ? Lawnf.Multiply(1500, ShootingManager.Damage) : 0;

        foreach (Plant plant in Lawnf.GetAllPlants(lawn))
        {
            if (plant == null || plant.thePlantHealth <= 0)
                continue;
            int recovery = fullRecovery
                ? plant.thePlantMaxHealth
                : Lawnf.MultiplyPercent(plant.thePlantMaxHealth, BaseRecoveryPercent);
            plant.Recover(recovery);
            if (grantShield)
                plant.GetShield(RecoveryShield);
            if (factory == null)
                continue;

            Vector3 position = plant.transform.position;
            var shot = factory.SetBullet(position.x, position.y + LunarEssenceHeight, plant.thePlantRow,
                LunarEssenceType, (int)BulletMoveWay.Throw);
            if (shot != null && shot.TryGetComponent<Bullet_lunarEssence>(out var essence))
            {
                essence.theBulletDamage = damage;
                essence.fromType = MixData.PlantType.Synergy_月光反应器;
                essence.BeginReactorDrop(position.y);
            }
        }
    }
}
