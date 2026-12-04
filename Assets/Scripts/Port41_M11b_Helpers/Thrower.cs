using UnityEngine;

public class Thrower : Shooter
{
    public float flightTime = 1.5f;

    protected override void Awake()
    {
        base.Awake();
        if (flightTime <= 0f) flightTime = 1.5f;
    }

    protected virtual bool CheckRange(Zombie zombie)
    {
        return zombie != null && zombie.theStatus != 1 && !zombie.isMindControlled && zombie.theZombieRow == thePlantRow;
    }

    protected virtual bool DetactiveEnermy() => ThrowerSearchZombie() != null;

    protected Plant FindUmbrella(Vector2 startPosition)
    {
        var list = Lawnf.GetAllPlants(board);
        foreach (var p in list)
        {
            if (p != null && (p.thePlantType == 26 || p.thePlantType == 1138 || p.thePlantType == 1139))
            {
                if (Vector2.Distance(p.transform.position, startPosition) < 2.2f)
                    return p;
            }
        }
        return null;
    }

    protected override int GetBulletType() => 0;
    protected virtual int GetBulletType2() => GetBulletType();

    protected override GameObject SearchZombie() => ThrowerSearchZombie()?.gameObject;

    protected virtual Zombie ThrowerSearchZombie()
    {
        if (board == null || board.zombieArray == null) return null;
        Zombie nearest = null;
        float bestX = float.MaxValue;
        for (int i = 0; i < board.zombieArray.Count; i++)
        {
            var go = board.zombieArray[i];
            if (go == null || !go.TryGetComponent<Zombie>(out var z) || !ThrowSearchZombie(z) || !CheckRange(z)) continue;
            if (z.theZombieRow == thePlantRow && z.transform.position.x >= transform.position.x - 0.5f && z.transform.position.x < bestX)
            {
                bestX = z.transform.position.x;
                nearest = z;
            }
        }
        return nearest;
    }

    public static bool ThrowSearchZombie(Zombie zombie)
    {
        return zombie != null && !zombie.isMindControlled && !zombie.beforeDying && !zombie.IsAwaitingVisibleEntrance
            && zombie.TryGetComponent<Collider2D>(out var collider) && collider.enabled && Lawnf.ThrowLandStatus(zombie);
    }

    protected override Bullet Shoot1()
    {
        var shot = LaunchLob(ThrowerSearchZombie(), GetBulletType(), attackDamage, thePlantRow);
        if (shot != null) UniqueEffect(shot);
        return shot;
    }

    protected override Bullet Shoot2()
    {
        var shot = LaunchLob(ThrowerSearchZombie(), GetBulletType2(), attackDamage, thePlantRow);
        if (shot != null) UniqueEffect2(shot);
        return shot;
    }

    protected virtual Bullet ShootZombie(Zombie target) =>
        target == null ? null : LaunchLob(target, GetBulletType(), attackDamage, target.theZombieRow);

    protected Bullet LaunchLob(Zombie target, int projectile, int damage, int row)
    {
        if (board == null) return null;
        var muzzle = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(.35f, .75f));
        var go = Port41BulletHelper.SpawnLobbedBullet(muzzle.x, muzzle.y, row, target != null ? target.gameObject : null,
            projectile, damage, 1.6f, flightTime);
        if (go == null || !go.TryGetComponent<Bullet>(out var shot)) return null;
        shot.Damage = damage;
        shot.parentPlant = gameObject;
        shot.fromType = (MixData.PlantType)thePlantType;
        return shot;
    }

    protected void MelonShoot()
    {
        if (board == null) return;
        Zombie target = ThrowerSearchZombie();
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.2f, 0.45f, 0f));
        int dmg = attackDamage;
        var go = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, thePlantRow, target != null ? target.gameObject : null, GetBulletType(), dmg, 1.8f, Mathf.Max(0.4f, flightTime));
        if (go != null && go.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.theBulletDamage = dmg;
            if (target != null) bullet.ThrowTo(target, origin, flightTime);
            else bullet.ThrowToNull(origin, flightTime);
            UniqueEffect(bullet);
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1.0f);
    }

    protected override void PlantShootUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        thePlantAttackCountDown -= Time.deltaTime * Mathf.Max(0.1f, thePlantSpeed);
        if (thePlantAttackCountDown <= 0f)
        {
            thePlantAttackCountDown = Mathf.Max(0.25f, thePlantAttackInterval + Random.Range(-0.15f, 0.15f));
            if (DetactiveEnermy())
            {
                if (anim != null) anim.SetTrigger("shoot");
                else AnimShoot();
            }
        }
    }
    protected virtual void SetShoot() { AnimShoot(); }
    protected virtual void UniqueEffect(Bullet bullet) { }
    protected virtual void UniqueEffect2(Bullet bullet) { }

    protected override GameObject FireShot()
    {
        var b = Shoot1();
        return b != null ? b.gameObject : null;
    }
}
