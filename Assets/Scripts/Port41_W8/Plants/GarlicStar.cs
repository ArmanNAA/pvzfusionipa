using System.Collections.Generic;
using UnityEngine;

public class GarlicStar : StarFruit
{
    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    protected GameObject FirePortBullet(int altOffsetY = 0) => board != null ? FireStarVolley() : null;

    protected override int GetBulletType() => 246;

    protected override GameObject FireShot() => FirePortBullet();

    protected override GameObject SetBullet(Vector3 origin, Vector2 direction, int bulletType, int damage)
    {
        GameObject shot = Port41BulletHelper.SpawnDirectionalBullet(
            origin.x, origin.y, thePlantRow, direction, bulletType, attackDamage, 7f, false);
        if (shot != null && shot.TryGetComponent<Bullet_star>(out var star))
        {
            star.movingToCircle = false;
            star.track = false;
            star.currentDireciton = direction.normalized;
            star.fromType = (MixData.PlantType)thePlantType;
        }
        return shot;
    }

    public override bool OnEat(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1) return false;
        zombie.EatGarlic(this, 1f, true);
        return true;
    }

    public virtual void OnEat()
    {
        OnEat(FindNearestZombieInRange(2.0f));
    }

    protected virtual void SetBullet(Transform _transform, BulletMoveWay theMovingWay)
    {
        if (board == null || _transform == null) return;
        SetBullet(_transform.position, _transform.right, GetBulletType(), attackDamage);
    }
}
