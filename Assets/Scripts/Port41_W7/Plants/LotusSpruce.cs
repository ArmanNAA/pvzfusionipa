using UnityEngine;

public class LotusSpruce : Plant
{
    protected float _portAttackTimer;

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(10f);
    }

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0) return;

        if (this.GetPlantStatus() != PlantStatus.Raised) return;

        _portAttackTimer -= Time.deltaTime;
        if (_portAttackTimer > 0f) return;

        _portAttackTimer = 1f;
        Recover();
    }

    public override void AttributeEvent()
    {
        Charge();
        this.SetAttributeCountdown(10f);
    }

    public virtual void Charge()
    {
        this.AddAttributeCount(1);
        if (this.GetAttributeCount() >= 5 && this.GetPlantStatus() == PlantStatus.Default)
        {
            anim?.SetTrigger("recover");
            this.SetPlantStatus(PlantStatus.Raised);
        }

        InitText();
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.cyan, () => this.GetAttributeCount().ToString());
    }

    protected virtual void AnimShoot()
    {
        const int bulletType = 139;
        if (board == null || !GameAPP.bulletPrefab.TryGetValue(bulletType, out _)) return;

        Transform muzzle = transform.Find("Shoot") ?? transform.Find("shoot");
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, muzzle, new Vector3(0.45f, 0.35f, 0f));
        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, bulletType,
            (int)BulletMoveWay.MoveRight, attackDamage);
        GameAPP.PlaySound(68, 0.5f, 1f);
        if (shot != null && shot.TryGetComponent<Bullet>(out var projectile))
        {
            projectile.Damage = attackDamage;
            projectile.StraightSpeed *= 2f;
        }
    }

    protected virtual void Recover()
    {
        foreach (Plant plant in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (plant != null && plant.thePlantHealth > 0) plant.Recover(50);
        }

        ParticleManager.Instance?.SetParticle(85, transform.position + Vector3.up * 0.5f, thePlantRow);
        GameAPP.PlaySound(68, 0.5f, 1f);
        this.AddAttributeCount(-1);
        if (this.GetAttributeCount() <= 0)
        {
            anim?.SetTrigger("fade");
            this.SetPlantStatus(PlantStatus.Default);
            this.SetAttributeCount(0);
        }

        InitText();
    }
}
