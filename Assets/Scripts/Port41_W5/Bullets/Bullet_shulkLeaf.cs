using UnityEngine;

public class Bullet_shulkLeaf : Bullet_pierce
{
    private Transform leafVisual;

    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = int.MaxValue;
        if (transform.childCount > 0) leafVisual = transform.GetChild(0);
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        PlaySound(target);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (IsDestructionRequested || GameAPP.theGameStatus != 0) return;
        if (theMovingWay == (int)BulletMoveWay.SmoothTrack)
            SmoothTrackUpdate();
        if (leafVisual != null)
        {
            float xSpeed = theMovingWay == (int)BulletMoveWay.Spin ? 0f : currentDireciton.x;
            float rotationSpeed = xSpeed > 0f ? -600f : 600f;
            leafVisual.Rotate(0f, 0f, rotationSpeed * Time.fixedDeltaTime);
        }
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
