using UnityEngine;

public class Bullet_lourCactus : Bullet
{
    private CattailLour owner;
    private Vector2 launchDirection;
    private float releaseTime;

    internal void BindOwner(CattailLour plant)
    {
        owner = plant;
        parentPlant = plant.gameObject;
        fromType = (MixData.PlantType)plant.thePlantType;
    }

    internal void LaunchFromSupply(float verticalDirection)
    {
        launchDirection = new Vector2(1f, verticalDirection * 0.35f).normalized;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            base.HitZombie(zombie);
            return;
        }

        bool wasAlive = IsAlive(target);
        target.TakeSourcedDamage(HitDamageType, Damage, fromType);
        PlaySound(target);
        Die();
        if (wasAlive && !IsAlive(target) && owner != null)
            owner.Supply(false);
    }

    private static bool IsAlive(Zombie target) =>
        target.theHealth > 0f && !target.beforeDying && target.theStatus != (int)ZombieStatus.Dying;

    protected override void Update()
    {
        base.Update();
        if (IsDestructionRequested || GameAPP.theGameStatus != 0 || theMovingWay != (int)BulletMoveWay.Stable)
            return;

        releaseTime += Time.deltaTime;
        transform.position += (Vector3)(launchDirection * 6f * Time.deltaTime);
        if (releaseTime >= 0.2f)
            theMovingWay = 0;
    }
}
