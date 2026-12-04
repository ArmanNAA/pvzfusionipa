using UnityEngine;

public class CactusStar : StarFruit
{
    protected override int GetBulletType()
    {
        return 42;
    }

    protected override bool SearchUniqueZombie(Zombie zombie)
    {
        if (zombie == null || zombie.isMindControlled)
        {
            return false;
        }
        return zombie.theStatus != 1 && zombie.theStatus != 3 && zombie.theStatus != 9;
    }

    protected override GameObject SearchZombie()
    {
        if (Board.Instance == null)
        {
            return null;
        }
        foreach (GameObject item in Board.Instance.zombieArray)
        {
            if (item == null || !item.TryGetComponent<Zombie>(out var z)) continue;
            if (SearchUniqueZombie(z) && Port41ContentBootstrap.IsAirborneZombie(z))
            {
                return item;
            }
        }
        return null;
    }

    protected override GameObject SetBullet(Vector3 origin, Vector2 direction, int bulletType, int damage)
    {
        if (CreateBullet.Instance == null) return null;
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, thePlantRow, bulletType, -1);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            bullet.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
        return shot;
    }
}
