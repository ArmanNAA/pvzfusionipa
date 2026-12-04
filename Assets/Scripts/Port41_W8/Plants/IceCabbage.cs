using UnityEngine;

public class IceCabbage : Cabbage
{
    private float iceFastShootWindow;
    private float iceFastShootRecovery;
    private float iceFastShootSpeedBonus;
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
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        if (thePlantAttackInterval <= 0f)
            thePlantAttackInterval = 3f;
    }

    protected override void Update()
    {
        if (board != null && GameAPP.theGameStatus == 0)
        {
            if (iceFastShootWindow > 0f)
            {
                iceFastShootWindow = Mathf.Max(0f, iceFastShootWindow - Time.deltaTime);
                if (iceFastShootWindow == 0f)
                {
                    thePlantSpeed = Mathf.Max(0f, thePlantSpeed - iceFastShootSpeedBonus);
                    iceFastShootSpeedBonus = 0f;
                    thePlantAttackInterval = CabbagePotIntervals.IsOnCabbagePot(this) ? 2f : 3f;
                    iceFastShootRecovery = 1.5f;
                }
            }
            else if (iceFastShootRecovery > 0f)
                iceFastShootRecovery = Mathf.Max(0f, iceFastShootRecovery - Time.deltaTime);
        }
        base.Update();
    }

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        if (board == null) return null;
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, null,
            new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f));
        int damage = attackDamage;
        GameObject shot = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, thePlantRow, SearchZombie(),
            GetBulletType(), damage, 1.8f, 0.75f);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = damage;
            bullet.parentPlant = gameObject;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return shot;
    }

    protected override int GetBulletType() => 200;

    protected override GameObject FireShot() => FirePortBullet();

    protected override void PlantShootUpdate()
    {
        if (iceFastShootWindow <= 0f)
        {
            base.PlantShootUpdate();
            return;
        }

        float interval = thePlantAttackInterval;
        thePlantAttackInterval = 0.2f;
        try
        {
            base.PlantShootUpdate();
        }
        finally
        {
            thePlantAttackInterval = interval;
        }
    }

    public virtual void FastShoot()
    {
        if (board == null || GameAPP.theGameStatus != 0 || iceFastShootWindow > 0f || iceFastShootRecovery > 0f)
            return;

        iceFastShootWindow = 3f;
        iceFastShootSpeedBonus = thePlantSpeed * 2f;
        thePlantSpeed += iceFastShootSpeedBonus;
        thePlantAttackCountDown = 0.2f;
    }

    public virtual void IFastShoot() => FastShoot();

    public virtual void UniqueEffect()
    {
        // The inherited toss supplies the projectile source when the shot is created.
    }
}
