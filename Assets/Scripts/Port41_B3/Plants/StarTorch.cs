using System.Reflection;
using UnityEngine;

public class StarTorch : TorchWood
{
    // The projectile keeps the lantern hit policy in its protected state.
    private static readonly PropertyInfo LanternShot = typeof(Bullet_star).GetProperty(
        "IsLanternShot", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly PropertyInfo LanternStatus = typeof(Bullet_star).GetProperty(
        "LanternShotStatus", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo TrackingMultiplier = typeof(Bullet_star).GetField(
        "trackingSpeedMultiplier", BindingFlags.Instance | BindingFlags.NonPublic);

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision == null || !collision.TryGetComponent<Bullet_star>(out var star)
            || star.torchWood == gameObject || star.isZombieBullet || star.hasHitTarget || CreateBullet.Instance == null)
            return;

        switch (star.theBulletType)
        {
            case 42:
            case 43:
            case 104:
            case 144:
            case 146:
            case 147:
            case 190:
            case 191:
                return;
            case 189:
                FireStar(star, 191);
                return;
            default:
                FireStar(star, 104);
                return;
        }
    }

    private void FireStar(Bullet_star original, int bulletType)
    {
        int? moveWay = original.theMovingWay == (int)BulletMoveWay.Stable ? (int)BulletMoveWay.Track : null;
        JalaTorch.ConvertBullet(original, this, bulletType, 20, moveWay);
    }

    internal static void InheritStarState(Bullet_star replacement, Bullet_star original)
    {
        if (LanternShot?.GetValue(original) is true && LanternStatus?.GetValue(original) is BulletStatus status)
            replacement.BeginLanternShot(original.currentDireciton, false, status);

        replacement.track = original.track;
        replacement.InheritBackwardShot(original);
        if (TrackingMultiplier?.GetValue(original) is float multiplier)
            TrackingMultiplier.SetValue(replacement, multiplier);
    }
}
