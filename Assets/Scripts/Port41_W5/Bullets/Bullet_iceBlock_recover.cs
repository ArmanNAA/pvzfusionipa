using System.Collections.Generic;
using UnityEngine;

public class Bullet_iceBlock_recover : Bullet_cabbage
{
    private int _pierceLeft = 4;
    private bool _resolvingLanding;
    private BulletStatus recoveryStatus;

    internal static void LaunchHome(Plant source, Vector3 origin, BulletStatus status = BulletStatus.Default)
    {
        const int projectile = 137;
        if (source.board == null || GameAPP.theGameStatus != 0 || GameAPP.bulletPrefab[projectile] == null) return;

        var shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, source.thePlantRow,
            bulletType: projectile, movingWay: (int)BulletMoveWay.Throw);
        if (shot == null || !shot.TryGetComponent<Bullet_iceBlock_recover>(out var bullet)) return;

        bullet.parentPlant = source.gameObject;
        bullet.fromType = (MixData.PlantType)source.thePlantType;
        bullet.recoveryStatus = status;
        bullet.Damage = 0;
        const float flightTime = 1f;
        float gravity = Physics2D.gravity.y * 1.5f;
        var mover = shot.AddComponent<Port41LobbedBulletMover>();
        Vector3 destination = source.transform.position;
        if (status == BulletStatus.Super)
        {
            // The furnace clears vertical launch velocity after solving the trajectory.
            var velocity = new Vector2((destination.x - origin.x) / flightTime, 0f);
            mover.InitFragmentFlight(bullet, velocity, Vector2.up * gravity);
        }
        else
        {
            float arcHeight = -gravity * flightTime * flightTime / 8f;
            mover.InitArc(origin, destination, null, arcHeight, flightTime);
        }
    }

    public override void HitLand()
    {
        if (IsDestructionRequested || _resolvingLanding) return;
        _resolvingLanding = true;

        int row = Mathf.Clamp(theBulletRow, 0, 11);
        ParticleManager.Instance?.SetParticle(24, transform.position, row);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);

        var owner = parentPlant != null ? parentPlant.GetComponent<Plant>() : null;
        int col = owner != null ? owner.thePlantColumn : Lawnf.GetColumnFromX(transform.position.x);
        var plants = Lawnf.Get3x3Plants(col, owner != null ? owner.thePlantRow : theBulletRow);
        if (fromType == MixData.PlantType.UltimateFurnace)
        {
            ApplyUltimateEssence(plants);
            Die();
            return;
        }
        foreach (var plant in plants)
        {
            if (plant == null || plant.thePlantHealth <= 0) continue;

            plant.Recover(50);
            if (recoveryStatus == BulletStatus.Super) continue;

            // A Lotus essence gives the authored five-second firing boost.
            EffectManager.SetEffect(plant, EffectType.CherryFastShoot, 5f, 0.3f);
            ParticleManager.Instance?.SetParticle(103, plant.transform.position, Mathf.Clamp(plant.thePlantRow, 0, 11));
        }
        Die();
    }

    private static void ApplyUltimateEssence(List<Plant> plants)
    {
        bool enhancedRecovery = Lawnf.TravelUltimate(UltiBuff.究炉恢复);
        bool increaseMaxHealth = Lawnf.TravelUltimate(UltiBuff.究炉回韧);
        int recovery = enhancedRecovery ? 200 : 100;
        int remainingThaws = enhancedRecovery ? 3 : 1;

        foreach (var plant in plants)
        {
            if (plant == null || plant.thePlantHealth <= 0) continue;
            var plantType = (MixData.PlantType)plant.thePlantType;
            if (increaseMaxHealth)
            {
                int baseHealth = Mathf.RoundToInt(PlantDataManager.GetPlantData(plantType).plantHealth);
                plant.thePlantMaxHealth += Lawnf.MultiplyPercent(baseHealth, 0.2f);
            }
            float bodyRecovery = recovery;
            if (plant.GetEffects().TryGetValue(EffectType.Curse, out var curse) && curse.Value > 0f)
            {
                float lifted = Mathf.Min(bodyRecovery, curse.Value);
                curse.Value -= lifted;
                bodyRecovery -= lifted;
            }
            if (bodyRecovery >= 1f)
                plant.Recover((int)bodyRecovery);
            if (TypeMgr.IsSnowPlant(plantType))
                plant.GetShield(recovery);
        }

        foreach (var plant in plants)
        {
            if (remainingThaws == 0) break;
            if (plant == null || plant.thePlantHealth <= 0
                || !plant.TryGetComponent<Animator>(out var animator) || animator.speed != 0f)
                continue;

            plant.TryBeActive(force: true);
            remainingThaws--;
        }
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested || _resolvingLanding) return;
        if (Damage == 0 || zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        if (TryRecordDistinctHit(zombie))
        {
            target.TakeDamage(5, theBulletDamage);
            target.SetCold(8f);
            PlaySound(target);
            _pierceLeft--;
        }

        if (_pierceLeft <= 0)
            HitLand();
        else
            hasHitTarget = false;
    }
}
