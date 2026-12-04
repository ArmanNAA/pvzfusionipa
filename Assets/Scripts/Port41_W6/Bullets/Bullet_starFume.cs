using UnityEngine;

public class Bullet_starFume : Bullet_pierce
{
    private const int StarBullet = 39;

    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = 3;
    }

    protected override void HitZombie(GameObject zombie)
    {
        SetBullet(30f, BulletMoveWay.Free);
        SetBullet(-30f, BulletMoveWay.Free);
        SetBullet(90f, BulletMoveWay.Free);
        SetBullet(-90f, BulletMoveWay.Free);
        SetBullet(180f, BulletMoveWay.Left);
    }

    public void SetBullet(float angle, BulletMoveWay theMovingWay)
    {
        Vector3 position = transform.position;
        float radians = angle * Mathf.Deg2Rad;
        Vector2 direction = theMovingWay == BulletMoveWay.Left
            ? Vector2.left
            : new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        GameObject star = Port41BulletHelper.SpawnDirectionalBullet(position.x, position.y, theBulletRow,
            direction, StarBullet, theBulletDamage, rotateRoot: true);
        if (star != null && star.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = theBulletDamage;
            bullet.fromType = fromType;
        }
    }
}
