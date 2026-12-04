using UnityEngine;

public class BulletMovement
{
    public Bullet bullet;
    public static Vector3 MoveTowardsInPlane(Vector3 from, Vector2 target, float distance)
    {
        Vector2 position = Vector2.MoveTowards(from, target, distance);
        return new Vector3(position.x, position.y, from.z);
    }

    /// <summary>Consumes the remaining travel across lane edges and reports whether flight can continue.</summary>
    public static bool TryAdvanceInLane(float currentX, float travel, float left, float right,
        ref int heading, ref int remainingBounces, out float nextX)
    {
        nextX = currentX;
        if (!(left < right) || float.IsInfinity(left) || float.IsInfinity(right)
            || float.IsInfinity(currentX) || float.IsNaN(currentX)
            || !(travel >= 0f) || float.IsInfinity(travel))
            return false;

        nextX = Mathf.Clamp(currentX, left, right);
        heading = heading < 0 ? -1 : 1;
        while (travel > 0f)
        {
            float edge = heading < 0 ? left : right;
            float distanceToEdge = Mathf.Abs(edge - nextX);
            if (travel <= distanceToEdge)
            {
                nextX += heading * travel;
                return true;
            }

            nextX = edge;
            if (remainingBounces <= 0)
                return false;

            remainingBounces--;
            heading = -heading;
            travel -= distanceToEdge;
        }
        return true;
    }

    public bool CanHit(Zombie zombie)
    {
        if (bullet != null)
            return !bullet.hasHitTarget && BulletHitFilter.CanHit(bullet, zombie);
        if (zombie == null || zombie.theStatus == 1) return false;
        return Lawnf.InLandStatus(zombie.theStatus);
    }

    public bool CanSearch(Zombie zombie)
    {
        if (bullet != null)
            return BulletHitFilter.CanSearch(bullet, zombie);
        if (zombie == null || zombie.theStatus == 1) return false;
        if (zombie.shadow != null && zombie.shadow.transform.position.x > 9.6f) return false;
        return Lawnf.InLandStatus(zombie.theStatus);
    }

    public virtual void ShadowUpdate()
    {
        if (bullet == null || bullet.shadow == null) return;
        Vector3 pos = bullet.transform.position;
        float landY = Mouse.Instance != null ? Mouse.Instance.GetLandY(pos.x, bullet.theBulletRow) : bullet.startPosition.y;
        bullet.shadow.transform.SetPositionAndRotation(new Vector3(pos.x, landY, bullet.shadow.transform.position.z), Quaternion.identity);
    }
}
