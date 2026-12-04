using UnityEngine;

public class StarHypno : Plant
{
    private const int StarProjectile = 39;
    private const int SpiralSteps = 60;
    private const float StepInterval = 0.1f;
    private bool consumed;

    public override bool OnEat(Zombie zombie)
    {
        if (consumed || zombie == null || zombie.theStatus == (int)ZombieStatus.Dying) return false;
        consumed = true;
        var source = (MixData.PlantType)thePlantType;
        int damage = attackDamage;
        Die();
        zombie.SetMindControl(0);

        var scheduler = GameAPP.delayAction;
        if (scheduler != null)
        {
            for (int step = 0; step < SpiralSteps; step++)
            {
                int stepIndex = step;
                scheduler.SetAction(() => EmitVolley(zombie, stepIndex, damage, source), stepIndex * StepInterval);
            }
        }
        return true;
    }

    public virtual void OnEat() => OnEat(Lawnf.GetNearestZombie(transform.position, thePlantRow, 2f));

    private static void EmitVolley(Zombie zombie, int step, int damage, MixData.PlantType source)
    {
        if (zombie == null || zombie.board == null || zombie.board != Board.Instance || zombie.theStatus == (int)ZombieStatus.Dying
            || !zombie.TryGetComponent<Collider2D>(out var collider) || !collider.enabled
            || GameAPP.bulletPrefab[StarProjectile] == null)
            return;

        Vector2 origin = collider.bounds.center;
        for (int ray = 0; ray < 5; ray++)
        {
            float angle = 20f * (step + 3 * ray);
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, zombie.theZombieRow,
                StarProjectile, (int)BulletMoveWay.Free);
            if (shot == null || !shot.TryGetComponent<Bullet_star>(out var star)) continue;
            shot.transform.rotation = rotation;
            star.BeginScaredyShot(rotation * Vector3.right);
            star.fromType = source;
            star.Damage = damage;
        }
    }
}
