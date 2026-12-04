using UnityEngine;

public class IcePeach : Shooter
{
    private const int IcePeachBulletType = 129;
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
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        if (!CanLaunch()) return null;
        Vector3 origin = GetPeachOrigin(altOffsetY);
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, thePlantRow,
            IcePeachBulletType, (int)BulletMoveWay.MoveRight);
        ConfigureShot(shot, angled: false);
        return shot;
    }

    protected override GameObject FireShot()
    {
        GameObject shot = FirePortBullet();
        if (shot == null) return null;

        GameAPP.PlaySound(68, 0.5f, 1f);
        AngleShoot();
        return shot;
    }

    public virtual void AngleShoot()
    {
        if (!CanLaunch()) return;
        Vector3 origin = GetPeachOrigin(0);
        FireSideShot(origin, 15f);
        FireSideShot(origin, 30f);
        FireSideShot(origin, -15f);
        FireSideShot(origin, -30f);
    }

    public new virtual void Shoot1() => AnimShoot();

    private bool CanLaunch()
    {
        return board != null && GameAPP.theGameStatus == 0 && CreateBullet.Instance != null
            && GameAPP.bulletPrefab.TryGetValue(IcePeachBulletType, out var prefab) && prefab != null;
    }

    private Vector3 GetPeachOrigin(int altOffsetY)
    {
        Transform muzzle = Port41BulletHelper.FindChildRecursive(transform, "bullet");
        return Port41BulletHelper.GetShootOrigin(transform, muzzle,
            new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f)) + Vector3.right * 0.1f;
    }

    private void FireSideShot(Vector3 origin, float angle)
    {
        Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
        GameObject shot = Port41BulletHelper.SpawnDirectionalBullet(origin.x, origin.y, thePlantRow,
            direction, IcePeachBulletType, attackDamage, rotateRoot: true);
        ConfigureShot(shot, angled: true);
    }

    private void ConfigureShot(GameObject shot, bool angled)
    {
        if (shot == null || !shot.TryGetComponent<Bullet_icePeach>(out var bullet)) return;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.FreeAim = angled;
        bullet.requireSameLane = !angled;
    }
}
