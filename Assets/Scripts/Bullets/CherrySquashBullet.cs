using UnityEngine;

public class CherrySquashBullet : SquashBullet
{
    protected override void AttackZombie()
    {
        var owner = GetComponentInParent<Board>();
        if (owner == null || owner != Board.Instance) return;

        Vector2 position = (Vector2)transform.position + Vector2.up * 0.5f;
        var blast = owner.boardAction.CreateConfiguredCherryBlast(position, theBulletRow,
            CherryBombType.Bullet, theBulletDamage, fromType, isZombieBullet);
        if (blast != null) blast.Detonate();
    }
}
