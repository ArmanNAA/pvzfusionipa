using UnityEngine;

public class IceDoomFume : Shooter
{
    protected override GameObject FireShot()
    {
        Bullet projectile = ShootIceDoomFume();
        return projectile != null ? projectile.gameObject : null;
    }

    protected override GameObject SearchZombie()
    {
        if (board == null || board.zombieArray == null) return null;

        float originX = shadow != null ? shadow.transform.position.x : transform.position.x;
        foreach (GameObject unit in board.zombieArray)
        {
            if (unit == null || !unit.TryGetComponent<Zombie>(out var target)
                || target.theZombieRow != thePlantRow || target.IsAwaitingVisibleEntrance) continue;

            float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
            if (x > originX && SearchUniqueZombie(target)) return unit;
        }

        return null;
    }

    protected override Bullet Shoot1() => ShootIceDoomFume();

    private Bullet ShootIceDoomFume()
    {
        if (board == null || CreateBullet.Instance == null) return null;

        Transform muzzle = transform.Find("Shoot") ?? transform;
        Vector3 origin = muzzle.position;
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x + 0.1f, origin.y, thePlantRow, 24, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var projectile)) return null;

        projectile.Damage = attackDamage;
        projectile.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return projectile;
    }
}
