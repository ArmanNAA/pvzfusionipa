using UnityEngine;

public class ThreeSeaShroom : ThreePeater
{
    private float age;
    private float sweepTimer;
    private float burstTimer;
    private int volleys;
    private int burst;
    private int growthStage;

    public bool Grown => growthStage > 0;
    public bool Sweeping => volleys > 0;
    internal int GrowthStage => growthStage;

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null)
            shoot = transform.Find("headPos2/Shoot") ?? Port41BulletHelper.FindChildRecursive(transform, "Shoot");
    }

    protected override int GetBulletType() => (int)CreateBullet.BulletType.Puff;

    protected override void Start()
    {
        base.Start();
        ShowGrowthStage();
    }

    internal void RestoreGrowthStage(int stage)
    {
        growthStage = Mathf.Max(0, stage);
        age = Grown ? 120f : 0f;
        ShowGrowthStage();
    }

    private void ShowGrowthStage()
    {
        if (Grown && anim != null)
            anim.Play("grown", anim.GetLayerIndex("growth"));
    }

    protected override Bullet Shoot1()
    {
        if (Sweeping) return null;

        if (Grown && Random.value < 0.05f)
        {
            BeginSweep();
            return null;
        }

        Bullet shot = base.Shoot1();
        if (Grown)
        {
            burst = 3;
            burstTimer = 0.16f;
        }
        return shot;
    }

    private void BeginSweep()
    {
        CancelInvoke("ExtraBullet");
        volleys = 50;
        if (anim != null)
            anim.SetBool("sweeping", true);
        sweepTimer = 0f;
        GameAPP.PlaySound(66, 0.5f, 1f);
    }

    public bool Mature()
    {
        if (Grown) return false;
        age = 120f;
        growthStage = 1;
        if (anim != null)
            anim.SetTrigger("grow");
        BeginSweep();
        return true;
    }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
        if (!this.IsPlantActive() || isCrashed) return;

        float workRate = hoverGardenPlant != null ? hoverGardenPlant.WorkRate : 1f;
        if (!Grown)
        {
            age += dt * workRate;
            if (age >= 120f)
                Mature();
        }

        sweepTimer -= dt;
        if (volleys > 0)
        {
            while (volleys > 0 && sweepTimer <= 0f)
            {
                TierTwoSweep.Fire(this, GetBulletType(), 50 - volleys, null, 1);
                volleys--;
                if (anim != null)
                    anim.SetBool("sweeping", volleys > 0);
                sweepTimer += 0.1f;
            }
        }

        if (burst > 0)
        {
            burstTimer -= dt * thePlantSpeed * workRate;
            while (burst > 0 && burstTimer <= 0f)
            {
                base.Shoot1();
                if (anim != null)
                    anim.SetTrigger("pulse");
                burst--;
                burstTimer += 0.16f;
            }
        }
    }

    protected override void PlantShootUpdate()
    {
        if (volleys == 0 && burst == 0)
            base.PlantShootUpdate();
    }
}
