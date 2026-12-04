using UnityEngine;

public class CattailGirl : Shooter
{
    private float existTime;
    private readonly float floatStrength = 0.05f;
    private readonly float frequency = 1.2f;
    private bool deathHandled;

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    private GameObject AnimShoot2() => Shoot2()?.gameObject;

    protected override Bullet Shoot1() => ShootTrackingProjectile("Shoot1", 20);

    protected override Bullet Shoot2() => ShootTrackingProjectile("Shoot2", 20);

    protected Bullet ShootTrackingProjectile(string muzzleName, int projectileType, int? sound = null)
    {
        if (board == null || CreateBullet.Instance == null) return null;
        Transform muzzle = transform.Find(muzzleName);
        if (muzzle == null) return null;

        // Legacy iOS bullet movement mode 6 implements the PC Track movement.
        Vector3 origin = muzzle.position;
        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, projectileType, 6);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        if (projectileType == 37) bullet.FreeAim = true;
        GameAPP.PlaySound(sound ?? Random.Range(3, 5), 0.5f, 1f);
        return bullet;
    }

    protected override void Update()
    {
        base.Update();
        existTime += Time.deltaTime;
        float offset = Mathf.Sin(existTime * frequency) * floatStrength;
        transform.position = startPos + Vector3.up * offset;
    }

    protected override GameObject SearchZombie()
    {
        if (board == null || board.zombieArray == null) return null;
        float entrance = IOSDisplayAdapter.UsesLetterbox
            ? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f) : 9.2f;
        foreach (GameObject unit in board.zombieArray)
        {
            if (unit == null || !unit.TryGetComponent<Zombie>(out var zombie) || !SearchUniqueZombie(zombie))
                continue;
            Transform anchor = zombie.shadow != null ? zombie.shadow.transform : zombie.transform;
            if (anchor.position.x < entrance) return unit;
        }
        return null;
    }

    protected override bool SearchUniqueZombie(Zombie zombie)
    {
        if (zombie == null || zombie.isMindControlled || zombie.IsAwaitingVisibleEntrance)
            return false;

        switch ((ZombieStatus)zombie.theStatus)
        {
            case ZombieStatus.Dying:
            case ZombieStatus.Pol_jump:
            case ZombieStatus.Snokle_inWater:
            case ZombieStatus.Dolphinrider_jump:
            case ZombieStatus.Miner_digging:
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

    public override void Die(int reason = 0)
    {
        if (deathHandled) return;
        deathHandled = true;
        base.Die(reason);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        if (board == null || board.plantArray == null || board.createPlant == null
            || (reason != DieReason.Default && reason != DieReason.ByShovel)) return;

        foreach (GameObject unit in board.plantArray)
        {
            if (unit != null && unit.TryGetComponent<Plant>(out var plant) && plant != this
                && plant.thePlantColumn == thePlantColumn && plant.thePlantRow == thePlantRow
                && TypeMgr.IsPumpkin(plant.thePlantType))
            {
                board.createPlant.SetPlant(thePlantColumn, thePlantRow, (int)MixData.PlantType.LilyPad,
                    isFreeSet: true, allowSpecialSeed: true);
                return;
            }
        }
    }
}
