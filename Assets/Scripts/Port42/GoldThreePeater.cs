using UnityEngine;

public class GoldThreePeater : ThreePeater
{
    private const float superCooldown = 5f;
    private const float superShotInterval = 0.1f;
    private const string superShootingParameter = "superShooting";

    private double superElapsed;
    private int nextSuperVolley;
    private int superVolleyCount;

    private bool SuperShooting => nextSuperVolley > 0;

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null)
            shoot = transform.Find("headPos2/Shoot") ?? Port41BulletHelper.FindChildRecursive(transform, "Shoot");
    }

    public override bool SuperSkill() => BeginSuper(10);

    public bool StartUpgradeSuperSkill() => BeginSuper(50);

    private bool BeginSuper(int volleyCount)
    {
        if (!this.IsPlantActive() || isCrashed || board == null || board.isScaredyDream || flashCountDown > 0f || SuperShooting)
            return false;

        Recover(thePlantMaxHealth);
        superVolleyCount = volleyCount;
        superElapsed = 0.0;
        nextSuperVolley = 1;
        flashCountDown = superCooldown;
        CancelInvoke(nameof(ExtraGoldBullet));

        if (anim != null)
        {
            anim.ResetTrigger("shoot");
            anim.SetBool(superShootingParameter, true);
        }

        if (shadow != null)
            CreateParticle.SetParticle(69, shadow.transform.position + Vector3.up * 0.75f, thePlantRow);

        GameAPP.PlaySound(66, 0.5f, 1f);
        ShootSuperVolley(0);
        return true;
    }

    protected override void PlantShootUpdate()
    {
        if (!SuperShooting)
            base.PlantShootUpdate();
    }

    protected virtual void ConfigureThreePeaterBullet(Bullet bullet)
    {
        if (bullet == null) return;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;
        TierTwoBulletAppearance.Apply(bullet, "Gold");
    }

    private Vector3 GetMuzzlePosition()
    {
        Transform tr = shoot != null ? shoot : (transform.Find("headPos2/Shoot") ?? transform);
        return tr.position;
    }

    private Bullet SpawnLaneBullet(Vector3 origin, int row, BulletMoveWay moveWay)
    {
        GameObject obj = CreateBullet.Instance.SetBullet(origin.x, origin.y, row, GetBulletType(), (int)moveWay);
        if (obj == null || !obj.TryGetComponent<Bullet>(out var bullet)) return null;
        ConfigureThreePeaterBullet(bullet);
        return bullet;
    }

    private void ExtraGoldBullet()
    {
        if (board == null || thePlantHealth <= 0 || CreateBullet.Instance == null || SuperShooting) return;
        Vector3 pos = GetMuzzlePosition();
        SpawnLaneBullet(new Vector3(pos.x + 0.1f, pos.y, pos.z), thePlantRow, BulletMoveWay.MoveRight);
    }

    protected override Bullet Shoot1()
    {
        if (SuperShooting || board == null || CreateBullet.Instance == null) return null;

        Vector3 pos = GetMuzzlePosition();
        Vector3 origin = new Vector3(pos.x + 0.1f, pos.y, pos.z);
        int row = thePlantRow;

        Bullet center = SpawnLaneBullet(origin, row, BulletMoveWay.MoveRight);
        GameAPP.PlaySound(Random.Range(3, 5));

        if (board.roadNum <= 1)
        {
            Invoke(nameof(ExtraGoldBullet), 0.2f);
            return center;
        }
        if (row == 0)
        {
            SpawnLaneBullet(origin, row + 1, BulletMoveWay.Free);
            Invoke(nameof(ExtraGoldBullet), 0.2f);
            return center;
        }
        if (row == board.roadNum - 1)
        {
            SpawnLaneBullet(origin, row - 1, BulletMoveWay.Fly);
            Invoke(nameof(ExtraGoldBullet), 0.2f);
            return center;
        }

        SpawnLaneBullet(origin, row + 1, BulletMoveWay.Free);
        SpawnLaneBullet(origin, row - 1, BulletMoveWay.Fly);
        return center;
    }

    protected override void Update() => Tick(Time.deltaTime);

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus == 0 && SuperShooting && !this.IsPlantActive())
            AdvanceSuper(dt, false);
    }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
        AdvanceSuper(dt, true);
    }

    private void AdvanceSuper(float dt, bool canShoot)
    {
        if (!SuperShooting) return;
        if (thePlantHealth <= 0 || isAshy || board == null || board.isScaredyDream)
        {
            StopSuper();
            return;
        }

        superElapsed += dt;
        while (nextSuperVolley < superVolleyCount && superElapsed >= nextSuperVolley * superShotInterval)
        {
            if (canShoot)
                ShootSuperVolley(nextSuperVolley);
            nextSuperVolley++;
        }

        if (superElapsed >= superVolleyCount * superShotInterval)
            StopSuper();
    }

    private void ShootSuperVolley(int volleyIndex)
    {
        TierTwoSweep.Fire(this, (int)CreateBullet.BulletType.Pea, volleyIndex, "Gold", 1);
    }

    private void StopSuper()
    {
        nextSuperVolley = 0;
        if (anim != null)
            anim.SetBool(superShootingParameter, false);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        if (SuperShooting)
            StopSuper();
        base.DieEventMustExecute(reason);
    }
}
