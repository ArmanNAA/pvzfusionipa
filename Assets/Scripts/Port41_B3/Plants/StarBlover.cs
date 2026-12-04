using System.Collections.Generic;
using UnityEngine;

public class StarBlover : Blover
{
    protected readonly List<Bullet_star> starBullets = new List<Bullet_star>();
    protected int maxBullets = 20;
    private Transform head;
    private bool attracting;
    private const float OrbitRadius = 0.8f;

    protected virtual float AccelerateTime => 1.5f;
    protected virtual float ReleaseSpeedMultiplier => 1.5f;

    protected override void Awake()
    {
        base.Awake();
        if (AdvantureData.GetResult(41, 1)) this.SetPlantStatus(PlantStatus.Raised);
    }

    public override void AnimBlow()
    {
        if (attracting) return;
        GameAPP.PlaySound(87);
        BlowZombie();
        if (FogMgr.Instance != null) FogMgr.Blown();
        attracting = true;
        head = transform.Find("Blover_head") ?? transform;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!attracting || board == null || GameAPP.theGameStatus != 0) return;
        SetAccelerateTime();
        float radius = Lawnf.TravelUltimate(8) ? 10f : 3f;
        foreach (Bullet bullet in board.bulletArray)
        {
            if (starBullets.Count >= maxBullets) break;
            if (bullet is not Bullet_star star || star.isZombieBullet || star.hasHitTarget || star.movingToCircle
                || star.WasCaptured || Vector2.Distance(star.transform.position, head.position) > radius)
                continue;
            starBullets.Add(star);
            AddDamage(star);
            star.CaptureBeforeBlover(this);
        }
    }

    protected bool HasStarPumpkin()
    {
        foreach (Plant plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
            if (plant != null && plant.thePlantType == 1089) return true;
        return false;
    }

    protected virtual void SetAccelerateTime() => maxBullets = HasStarPumpkin() ? 80 : 20;

    protected virtual void AddDamage(Bullet_star star)
    {
        if (star.track) star.Damage = (int)(star.Damage * 1.5f);
        if (this.GetPlantStatus() == PlantStatus.Raised) star.Damage = (int)(star.Damage * 1.2f);
    }

    protected override void Update()
    {
        base.Update();
        if (!attracting || GameAPP.theGameStatus != 0) return;
        Vector2 center = head.position;
        for (int i = starBullets.Count - 1; i >= 0; --i)
        {
            Bullet_star star = starBullets[i];
            if (star == null || !star.IsCapturedBy(this))
            {
                starBullets.RemoveAt(i);
                continue;
            }
            if (star.accelerateTime >= AccelerateTime)
            {
                OnStarReleased();
                star.ReleaseFromBlover(true, ReleaseSpeedMultiplier);
                starBullets.RemoveAt(i);
                continue;
            }
            star.accelerateTime += Time.deltaTime;
            if (star.movingToCircle)
            {
                Vector2 position = star.transform.position;
                Vector2 radial = (position - center).normalized;
                if (radial == Vector2.zero) radial = Vector2.right;
                Vector2 rim = center + radial * OrbitRadius;
                star.transform.position = Vector2.MoveTowards(position, rim, 6f * Time.deltaTime);
                if (Vector2.Distance(star.transform.position, rim) < 0.1f)
                {
                    star.movingToCircle = false;
                    star.angle = Mathf.Atan2(radial.y, radial.x);
                }
            }
            else
            {
                star.angularSpeed = Mathf.Max(-6f, star.angularSpeed - Time.deltaTime);
                star.angle += star.angularSpeed * Time.deltaTime;
                star.transform.position = center + new Vector2(Mathf.Cos(star.angle), Mathf.Sin(star.angle)) * OrbitRadius;
            }
        }
    }

    protected virtual void OnStarReleased() => AdvantureMission.TryAddCount((AdvantureLevel)41);

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        foreach (var star in starBullets)
            if (star != null && star.IsCapturedBy(this)) star.ReleaseFromBlover(false);
        starBullets.Clear();
    }
}
