using System.Collections.Generic;
using UnityEngine;

public class SwordStarfruit : StarFruit
{
    private const int SwordBulletId = 51;

    protected override int GetBulletType() => SwordBulletId;

    public void AnimAttack()
    {
        Vector3 origin = shadow.transform.position + Vector3.up * .3f;
        AoeDamage.MidBomb(origin, 2f, zombieLayer, thePlantRow, attackDamage * 30 / 100, thePlantType);
        GameAPP.PlaySound(97, .5f, 1f);
    }

    protected override GameObject SearchZombie()
    {
        Vector2 origin = transform.position + Vector3.up * 0.3f;
        foreach (var collider in Physics2D.OverlapCircleAll(origin, 2f, zombieLayer))
        {
            if (collider.TryGetComponent<Zombie>(out var zombie) && SearchUniqueZombie(zombie))
                return zombie.gameObject;
        }

        return base.SearchZombie();
    }

    protected virtual void SetBullet(Transform _transform, BulletMoveWay theMovingWay)
    {
        if (board == null || _transform == null) return;
        int dmg = attackDamage;
        GameObject go = Port41BulletHelper.SpawnBullet(_transform.position.x, _transform.position.y, thePlantRow, GetBulletType(), (int)theMovingWay, dmg);
        if (go != null && go.TryGetComponent<Bullet>(out var b))
        {
            b.transform.rotation = _transform.rotation;
            if (theMovingWay == BulletMoveWay.Left) b.transform.Rotate(0f, 0f, 180f);
            b.fromType = (MixData.PlantType)thePlantType;
        }
    }
}
