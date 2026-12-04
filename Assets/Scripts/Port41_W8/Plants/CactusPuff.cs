using System.Collections;
using UnityEngine;

public class CactusPuff : Shooter
{
    private const int CactusBulletType = 37;
    private const float TrackSpeed = 6f;

    protected override void Start()
    {
        base.Start();
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override bool SearchUniqueZombie(Zombie zombie)
    {
        return zombie != null && zombie.theHealth > 0f && !zombie.beforeDying && !zombie.isMindControlled
            && !zombie.IsAwaitingVisibleEntrance && (IsFlying(zombie) || BulletHitFilter.CanHitGroundZombie(zombie));
    }

    protected override GameObject FireShot()
    {
        return FireCactus()?.gameObject;
    }

    public new virtual void Shoot1()
    {
        FireCactus();
    }

    private Bullet FireCactus()
    {
        if (board == null || GameAPP.theGameStatus != 0 || CreateBullet.Instance == null) return null;
        GameObject prefab = GameAPP.bulletPrefab[CactusBulletType];
        if (prefab == null || !prefab.TryGetComponent<Bullet_cactus>(out _)) return null;

        Transform nozzle = transform.Find("Shoot") ?? transform.Find("shoot") ?? transform.Find("S");
        Vector3 position = nozzle != null ? nozzle.position : transform.position + new Vector3(0.45f, 0.35f, 0f);
        // The port's built-in homing mode retargets across rows. Keep movement and acquisition together.
        var shot = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow, CactusBulletType, -1);
        if (shot == null || !shot.TryGetComponent<Bullet_cactus>(out var bullet)) return null;

        bullet.Damage = attackDamage;
        bullet.parentPlant = gameObject;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.StartCoroutine(TrackInLane(bullet, board));
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return bullet;
    }

    private static IEnumerator TrackInLane(Bullet bullet, Board board)
    {
        var nextTick = new WaitForFixedUpdate();
        Zombie target = null;
        Vector2 heading = Vector2.right;
        while (bullet != null && !bullet.hasHitTarget)
        {
            yield return nextTick;
            if (bullet == null || bullet.hasHitTarget || board == null) yield break;
            if (GameAPP.theGameStatus != 0) continue;

            if (!CanTrack(bullet, target)) target = FindTarget(bullet, board);
            Vector3 position = bullet.transform.position;
            if (BulletHitFilter.TryGetAimPoint(target, out var aim))
            {
                Vector2 direction = aim - (Vector2)position;
                if (direction.sqrMagnitude > 0.0001f) heading = direction.normalized;
                position = BulletMovement.MoveTowardsInPlane(position, aim, TrackSpeed * Time.fixedDeltaTime);
            }
            else
            {
                position += (Vector3)(heading * (TrackSpeed * Time.fixedDeltaTime));
            }

            bullet.transform.SetPositionAndRotation(position,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg));
            if (bullet.shadow != null)
            {
                float y = board.SceneLayout?.HeightAtX(bullet.theBulletRow, position.x) ?? bullet.startPosition.y - 0.6f;
                bullet.shadow.transform.SetPositionAndRotation(new Vector3(position.x, y, position.z), Quaternion.identity);
            }
        }
    }

    private static Zombie FindTarget(Bullet bullet, Board board)
    {
        Zombie best = null;
        float closest = float.PositiveInfinity;
        if (board.zombieArray == null) return null;

        foreach (var unit in board.zombieArray)
        {
            if (unit == null || !unit.TryGetComponent<Zombie>(out var zombie) || !CanTrack(bullet, zombie)
                || !BulletHitFilter.TryGetAimPoint(zombie, out var aim)) continue;

            float distance = (aim - (Vector2)bullet.transform.position).sqrMagnitude;
            bool flying = IsFlying(zombie);
            bool bestFlying = IsFlying(best);
            if (best == null || (flying && !bestFlying) || (flying == bestFlying && distance < closest))
            {
                best = zombie;
                closest = distance;
            }
        }
        return best;
    }

    private static bool CanTrack(Bullet bullet, Zombie zombie)
    {
        return BulletHitFilter.CanHitZombie(bullet, zombie, sameLane: true, allowAirborne: true)
            && !zombie.beforeDying && (IsFlying(zombie) || BulletHitFilter.CanHitGroundZombie(zombie));
    }

    private static bool IsFlying(Zombie zombie)
    {
        return zombie != null && (zombie.theStatus == (int)ZombieStatus.Flying || TypeMgr.IsAirborneZombie(zombie));
    }
}
