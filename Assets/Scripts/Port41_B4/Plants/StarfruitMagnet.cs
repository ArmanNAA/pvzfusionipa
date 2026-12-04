using UnityEngine;

public class StarfruitMagnet : StarFruit
{
    protected override int GetBulletType()
    {
        return 45;
    }

    protected override GameObject SetBullet(Vector3 origin, Vector2 dir, int bType, int dmg)
    {
        GameObject shot = base.SetBullet(origin, dir, bType, attackDamage);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        return shot;
    }

    protected virtual void SetBullet(Transform _transform, BulletMoveWay theMovingWay)
    {
        if (board == null || _transform == null) return;
        Vector3 origin = _transform.position;
        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, GetBulletType(), (int)theMovingWay, attackDamage);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.transform.rotation = _transform.rotation;
            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
    }
}
