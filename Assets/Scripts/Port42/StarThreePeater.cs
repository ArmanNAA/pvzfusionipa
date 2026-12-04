using UnityEngine;

public class StarThreePeater : ThreePeater
{
    private const float sweepDuration = 10f;
    private const float sweepShotInterval = 0.1f;
    private const int sweepVolleyCount = 100;
    private const int bulletPeaStarId = 227;
    private const int bulletStarId = 39;

    private double sweepElapsed;
    private int nextSweepVolley;

    public bool Sweeping => nextSweepVolley > 0;

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null)
            shoot = transform.Find("headPos2/Shoot") ?? Port41BulletHelper.FindChildRecursive(transform, "Shoot");
    }

    protected override int GetBulletType() => bulletPeaStarId;

    protected override Bullet Shoot1()
    {
        if (Sweeping) return null;

        Plant pumpkin = GetProtectingPumpkin();
        if (pumpkin != null && pumpkin.thePlantType == (int)MixData.PlantType.StarPumpkin && Random.value < 0.05f)
        {
            sweepElapsed = 0.0;
            nextSweepVolley = 1;
            if (anim != null)
                anim.SetBool("sweeping", true);
            CancelInvoke("ExtraBullet");
            TierTwoSweep.Fire(this, bulletStarId, 0, null, 5);
            return null;
        }

        return base.Shoot1();
    }

    protected override void PlantUpdate()
    {
        base.PlantUpdate();
        if (Sweeping && (!this.IsPlantActive() || isCrashed || board == null || board.isScaredyDream))
            StopSweep();
    }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
        AdvanceSweep(dt, true);
    }

    private void AdvanceSweep(float dt, bool canShoot)
    {
        if (!Sweeping) return;
        if (!this.IsPlantActive() || isCrashed || board == null || board.isScaredyDream)
        {
            StopSweep();
            return;
        }

        sweepElapsed += dt;
        while (nextSweepVolley < sweepVolleyCount && sweepElapsed >= nextSweepVolley * sweepShotInterval)
        {
            if (canShoot)
                TierTwoSweep.Fire(this, bulletStarId, nextSweepVolley, null, 5);
            nextSweepVolley++;
        }

        if (sweepElapsed >= sweepDuration)
            StopSweep();
    }

    protected override void PlantShootUpdate()
    {
        if (!Sweeping)
            base.PlantShootUpdate();
    }

    private void StopSweep()
    {
        nextSweepVolley = 0;
        if (anim != null)
            anim.SetBool("sweeping", false);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        if (Sweeping)
            StopSweep();
        base.DieEventMustExecute(reason);
    }
}
