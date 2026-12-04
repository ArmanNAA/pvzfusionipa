using UnityEngine;

public class GloomShroom : Shooter
{
    protected Collider2D[] colliders;
    protected GameObject center;
    protected readonly float range = 2f;

    protected override void Awake()
    {
        base.Awake();
        center = transform.Find("Shoot")?.gameObject;
    }

    protected override void Start()
    {
        if (board != null && board.isEveStarted && Lawnf.EveBalaced())
        {
            thePlantMaxHealth = 2000;
            thePlantHealth = 2000;
        }
        base.Start();
    }

    protected override GameObject SearchZombie()
    {
        if (center == null) return null;
        colliders = Physics2D.OverlapCircleAll(center.transform.position, range, zombieLayer);
        foreach (Collider2D hit in colliders)
        {
            if (hit.TryGetComponent<Zombie>(out var zombie)
                && Mathf.Abs(zombie.theZombieRow - thePlantRow) <= 1 && SearchUniqueZombie(zombie))
                return hit.gameObject;
        }
        return null;
    }

    protected override GameObject FireShot()
    {
        Shoot1();
        return null;
    }

    protected virtual void AttackZombie()
    {
        bool hitTarget = false;
        colliders = Physics2D.OverlapCircleAll(center.transform.position, range, zombieLayer);
        foreach (Collider2D hit in colliders)
        {
            if (!hit.TryGetComponent<Zombie>(out var zombie)
                || Mathf.Abs(zombie.theZombieRow - thePlantRow) > 1 || !CanDamageNearbyZombie(zombie))
                continue;
            hitTarget = true;
            zombie.TakeSourcedDamage(DamageType.NormalAll, attackDamage, (MixData.PlantType)thePlantType);
        }

        if (hitTarget) GameAPP.PlaySound(Random.Range(0, 3));
    }

    private static bool CanDamageNearbyZombie(Zombie zombie)
    {
        if (zombie == null || zombie.isMindControlled || zombie.IsAwaitingVisibleEntrance) return false;
        switch ((ZombieStatus)zombie.theStatus)
        {
            case ZombieStatus.Pol_jump:
            case ZombieStatus.Snokle_inWater:
            case ZombieStatus.Dolphinrider_jump:
            case ZombieStatus.Flying:
            case ZombieStatus.Miner_digging:
            case ZombieStatus.Imp_fly:
            case ZombieStatus.Polo_bigJump:
            case ZombieStatus.Boss:
            case ZombieStatus.Bungi_wating:
            case ZombieStatus.Bungi_down:
            case ZombieStatus.Bungi_up:
            case ZombieStatus.Bungi_awake:
                return false;
            default:
                return true;
        }
    }

    protected override Bullet Shoot1() => ShootCloud(37);

    protected Bullet ShootCloud(int particleType)
    {
        if (board == null || center == null) return null;
        CreateParticle.SetParticle(particleType, center.transform.position, board.VisualRow(thePlantRow));
        AttackZombie();
        return null;
    }
}
