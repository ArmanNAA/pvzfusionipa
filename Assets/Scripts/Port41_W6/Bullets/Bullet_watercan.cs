using UnityEngine;

public class Bullet_watercan : Bullet
{
    private Tower_waterCan excludedCan;
    private Tower_waterCan returnCan;
    private bool towerShot;

    internal void BeginTowerShot(Tower_waterCan launcher, Zombie target, bool allowReturnToLauncher)
    {
        towerShot = true;
        fromType = (MixData.PlantType)launcher.thePlantType;
        Damage = launcher.Damage;
        excludedCan = allowReturnToLauncher ? null : launcher;
        ThrowTo(target, duration: 1.5f);
        if (BulletHitFilter.TryGetAimPoint(target, out var position))
            targetPosition = position;
    }

    public bool SearchCan()
    {
        int col = Lawnf.GetColumnFromX(transform.position.x);
        if (!towerShot)
        {
            foreach (var plant in Lawnf.GetRangePlants(col, theBulletRow, 1, 1))
            {
                if (plant is TowerPlant tower)
                {
                    tower.Recover(20);
                    tower.FlashOnce();
                    return true;
                }
            }
            return false;
        }

        Tower_waterCan receiver = null;
        foreach (var plant in Lawnf.GetRangePlants(col, theBulletRow, 2, 0))
        {
            if (!(plant is Tower_waterCan can) || can == excludedCan || !can.IsPlantActive()) continue;
            if (receiver == null || can.PendingWaters < receiver.PendingWaters)
                receiver = can;
        }
        if (receiver == null) return false;

        returnCan = receiver;
        theBulletRow = receiver.thePlantRow;
        hasHitTarget = false;
        ThrowTo(receiver, duration: 1f);
        targetPosition = receiver.ShootOrigin;
        return true;
    }

    internal void TryReachCan(Tower_waterCan receiver)
    {
        if (returnCan == null || returnCan != receiver || IsDestructionRequested || GameAPP.theGameStatus != 0)
            return;
        returnCan = null;
        receiver.ReceiveWaterProjectile();
        Die();
    }

    protected override void FixedUpdate()
    {
        if (!towerShot)
        {
            base.FixedUpdate();
            return;
        }
        if (!IsDestructionRequested && GameAPP.theGameStatus == 0)
            JumpUpdate();
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (returnCan == null)
            base.OnTriggerEnter2D(collision);
    }

    public override void HitLand()
    {
        ParticleManager.Instance?.SetParticle(116, transform.position, theBulletRow);
        if (!towerShot) SearchCan();
        base.HitLand();
    }

    protected override void HitPlant(GameObject plant)
    {
        if (returnCan != null && returnCan.gameObject == plant)
            TryReachCan(returnCan);
        else
            base.HitPlant(plant);
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (!towerShot)
        {
            if (zombie != null && zombie.TryGetComponent<Zombie>(out var legacyTarget))
            {
                legacyTarget.TakeDamage(0, theBulletDamage);
                PlaySound(legacyTarget);
            }
            HitLand();
            return;
        }

        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }
        ParticleManager.Instance?.SetParticle(116, transform.position, theBulletRow);
        PlaySound(target);
        target.TakeSourcedDamage(DamageType.Shieldless, Damage, fromType);
        if (!SearchCan()) Die();
    }
}
