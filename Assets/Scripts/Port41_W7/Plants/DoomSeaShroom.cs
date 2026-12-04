using UnityEngine;

public class DoomSeaShroom : Plant
{
    private const int DoomProjectile = 152;
    private const float FlightTime = 1.5f;
    private const float UntargetedReach = 8f;

    public virtual void Eat()
    {
        if (board != null && GameAPP.theGameStatus == 0 && thePlantHealth > 0)
            anim?.SetTrigger("eat");
    }

    public virtual void CheckZombie()
    {
        targetZombie = FindDoomTarget();
    }

    protected virtual void AnimShoot()
    {
        if (board == null || GameAPP.theGameStatus != 0 || GameAPP.bulletPrefab[DoomProjectile] == null) return;

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, null, new Vector3(0.45f, 0.35f, 0f));
        CheckZombie();
        Zombie target = targetZombie;
        int row = target != null ? target.theZombieRow : thePlantRow;
        Vector2 destination = (Vector2)transform.position + Vector2.right * UntargetedReach;
        if (target != null && BulletHitFilter.TryGetAimPoint(target, out var aim))
        {
            destination = aim;
            if (target.TryGetComponent<Rigidbody2D>(out var body))
                destination += body.velocity * FlightTime;
        }

        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, row,
            bulletType: DoomProjectile, movingWay: (int)BulletMoveWay.Throw);
        if (shot == null || !shot.TryGetComponent<Bullet_doom_throw>(out var bullet)) return;

        bullet.Damage = attackDamage;
        bullet.parentPlant = gameObject;
        bullet.fromType = (MixData.PlantType)thePlantType;
        float arcHeight = -Physics2D.gravity.y * 1.5f * FlightTime * FlightTime / 8f;
        shot.AddComponent<Port41LobbedBulletMover>().InitArc(origin, destination, null, arcHeight, FlightTime);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    private Zombie FindDoomTarget()
    {
        Zombie nearest = null;
        float closestDistance = float.PositiveInfinity;
        Vector2 origin = transform.position;
        foreach (var zombie in Lawnf.GetAllZombies(board))
        {
            if (zombie == null || zombie.theZombieRow != thePlantRow || zombie.isMindControlled
                || zombie.IsAwaitingVisibleEntrance || !Lawnf.InPcLandStatus(zombie.theStatus)
                || zombie.transform.position.x <= origin.x)
                continue;

            float distance = ((Vector2)zombie.transform.position - origin).sqrMagnitude;
            if (distance < closestDistance)
            {
                nearest = zombie;
                closestDistance = distance;
            }
        }
        return nearest;
    }
}
