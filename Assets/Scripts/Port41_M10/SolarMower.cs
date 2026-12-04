using GameLevel.RogueShooting;
using UnityEngine;
using UnityEngine.Scripting;

public class SolarMower : Mower
{
    public Vector3 axis = Vector3.forward;
    public Board board;
    protected float timer;
    protected float maxTimer = 1.5f;

    protected virtual int ShotType => (int)CreateBullet.BulletType.SmallSun;
    protected virtual bool IsReactorLane(Board lawn)
    {
        if (lawn.mowerArray == null) return true;
        int preferredRow = Mathf.Min(1, lawn.roadNum - 1);
        SolarMower first = null;
        foreach (var entry in lawn.mowerArray)
        {
            if (entry == null || !entry.TryGetComponent<SolarMower>(out var other)
                || other is LunarMower || other.IsRetiring)
                continue;
            if (other.theMowerRow == preferredRow) return other == this;
            if (first == null) first = other;
        }
        return first == null || first == this;
    }
    protected virtual float ReactorInterval => Lawnf.TravelAdvanced(AdvBuff.Shooting_烈阳2) ? 5f : 10f;

    private void Start()
    {
        var lawn = Lawn;
        if (lawn == null || !lawn.boardTag.rogueShooting || this is LunarMower)
            return;

        // The Tier I grant fills every free lane before the new mowers start.
        if (!IsReactorLane(lawn))
        {
            Die();
            gameObject.SetActive(false);
            return;
        }

        var layout = lawn.SceneLayout;
        float x = layout?.WorldX(-2) ?? -7.5f;
        float y = layout?.CellToWorld(0, theMowerRow).y ?? (2.3f - 1.67f * theMowerRow);
        transform.position = new Vector3(x, y, 0f);
    }

    [Preserve]
    protected virtual void AnimShoot()
    {
        var lawn = Lawn != null ? Lawn : board;
        if (GameAPP.theGameStatus != 0 || lawn == null || lawn != Board.Instance
            || !isActiveAndEnabled || IsRetiring)
            return;

        if (lawn.boardTag.rogueShooting)
        {
            if (IsReactorLane(lawn)) FireReactor(lawn);
            return;
        }

        if (!lawn.TryGetComponent<CreateBullet>(out var factory))
            return;
        var muzzle = transform.Find("Cabbagepult_cabbage");
        var position = muzzle != null ? muzzle.position : transform.position + Vector3.up * 0.35f;
        factory.SetBullet(position.x + 0.3f, position.y, theMowerRow, ShotType, 0);
    }

    private void FireReactor(Board lawn)
    {
        const MixData.PlantType source = MixData.PlantType.Synergy_阳光反应器;
        int damage = Lawnf.Multiply(500, ShootingManager.Damage);
        if (Lawnf.TravelAdvanced(AdvBuff.Shooting_烈阳3))
            damage *= 2;

        if (Lawnf.TravelAdvanced(AdvBuff.Shooting_烈阳Max))
            SpawnSolarStar(lawn, damage, source);

        foreach (var zombie in Lawnf.GetAllZombies(lawn))
        {
            if (zombie.isMindControlled || zombie.theHealth <= 0 || zombie.theStatus == (int)ZombieStatus.Dying
                || zombie.theStatus == (int)ZombieStatus.Boss || zombie.IsAwaitingVisibleEntrance)
                continue;
            zombie.TakeSourcedDamage(DamageType.Normal, damage, source);
        }
    }

    private static void SpawnSolarStar(Board lawn, int damage, MixData.PlantType source)
    {
        GameAPP.PlaySound(95);
        var prefab = Resources.Load<GameObject>("items/SolarStar");
        if (prefab == null || !prefab.TryGetComponent<BigStar>(out var authoredStar))
            return;

        var star = Instantiate(authoredStar, lawn.transform, worldPositionStays: true);
        star.baseDamage = damage;
        star.fromType = source;
    }

    protected override void Update()
    {
        base.Update();
        var lawn = Lawn != null ? Lawn : board;
        if (GameAPP.theGameStatus != 0 || lawn == null || lawn != Board.Instance || IsRetiring)
            return;

        timer -= Time.deltaTime;
        if (timer > 0f)
            return;
        if (lawn.boardTag.rogueShooting)
        {
            if (IsReactorLane(lawn)) QueueShot(ReactorInterval);
            return;
        }
        if (lawn.zombieArray == null)
            return;
        foreach (var entry in lawn.zombieArray)
        {
            if (entry == null || !entry.activeInHierarchy || !entry.TryGetComponent<Zombie>(out var target)
                || target.isMindControlled || target.theHealth <= 0 || target.theStatus == (int)ZombieStatus.Dying
                || target.IsAwaitingVisibleEntrance || target.theZombieRow != theMowerRow
                || entry.transform.position.x <= transform.position.x)
                continue;
            QueueShot(Mathf.Max(0.1f, maxTimer));
            break;
        }
    }

    private void QueueShot(float interval)
    {
        timer = interval;
        if (!TryTriggerAnimation("shoot"))
            AnimShoot();
    }
}
