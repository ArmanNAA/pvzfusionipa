using UnityEngine;

public class Bullet_butter_squash : Bullet_kernal_squash
{
    public override void AttackZombies(Vector2 center, int row, int maxRow) => base.AttackZombies(center, row, maxRow);

    protected override void AfterSquashHit(Zombie target, int hitIndex)
    {
        if (hitIndex < 3) target.Buttered(4f, true);
    }
}
