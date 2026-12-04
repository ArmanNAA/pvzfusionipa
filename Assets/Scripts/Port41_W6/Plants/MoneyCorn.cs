using UnityEngine;

public class MoneyCorn : Cornpult
{
    protected override int GetBulletType() => thePlantType == 1138 ? 76 : 77;
    protected override int GetBulletType2() => thePlantType == 1138 ? 78 : 79;

    public void AnimSuperShoot()
    {
        Zombie nearest = null;
        float shortest = float.PositiveInfinity;
        bool foundInRow = false;
        foreach (var enemy in Lawnf.GetAllZombies(board))
        {
            if (!ThrowSearchZombie(enemy)) continue;
            bool sameRow = enemy.theZombieRow == thePlantRow;
            if (foundInRow && !sameRow) continue;
            float distance = ((Vector2)(enemy.shadow.transform.position - shadow.transform.position)).sqrMagnitude;
            if (distance >= shortest && sameRow == foundInRow) continue;
            nearest = enemy;
            foundInRow = sameRow;
            shortest = distance;
        }
        if (nearest != null) ShootZombie(nearest);
    }

    protected override Bullet ShootZombie(Zombie target)
    {
        var shot = LaunchLob(target, 80, attackDamage / 2 * 15, target.theZombieRow);
        if (shot != null) UniqueEffect(shot);
        return shot;
    }
}
