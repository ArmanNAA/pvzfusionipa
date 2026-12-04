using UnityEngine;

public class UltimateSpruce : Shooter
{
    private const int LeafBulletType = 142;
    private const float AttributeInterval = 5f;
    private Transform muzzle;

    protected override void Awake()
    {
        base.Awake();
        muzzle = Port41BulletHelper.FindChildRecursive(transform, "flower")
            ?? Port41BulletHelper.FindChildRecursive(transform, "Shoot")
            ?? Port41BulletHelper.FindChildRecursive(transform, "shoot");
        this.SetAttributeCountdown(AttributeInterval);
    }

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.5f;
    }

    protected override GameObject FireShot()
    {
        if (board == null || GameAPP.theGameStatus != 0 ||
            !GameAPP.bulletPrefab.TryGetValue(LeafBulletType, out var prefab) ||
            prefab == null || !prefab.TryGetComponent<Bullet_shulkLeaf_ultimate>(out _))
            return null;

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, muzzle, new Vector3(0.45f, 0.35f, 0f));
        int damage = attackDamage;
        if (Lawnf.TravelAdvanced(AdvBuff.Shooting_云杉质变))
            damage += Mathf.Min(Lawnf.MultiplyPercent(shieldHealth, 0.6f), 3 * damage);

        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x + 0.1f, origin.y, thePlantRow,
            LeafBulletType, (int)BulletMoveWay.SmoothTrack, damage);
        if (shot != null && shot.TryGetComponent<Bullet_shulkLeaf_ultimate>(out var leaf))
        {
            leaf.Damage = damage;
            leaf.parentPlant = gameObject;
            leaf.fromType = (MixData.PlantType)thePlantType;
            leaf.SetLaunchLevel(this.GetShootingLevel());
            GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        }
        return shot;
    }

    public new virtual void Shoot1() => AnimShoot();

    public virtual void StealHealth()
    {
        this.AddAttributeCount(1);
        InitText();
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;

        StealHealth();
        this.SetAttributeCountdown(AttributeInterval);
        int energy = this.GetAttributeCount();
        if (energy <= 100) return;

        var recipients = Lawnf.Get3x3Plants(thePlantColumn, thePlantRow);
        recipients.RemoveAll(plant => plant == null || plant.thePlantHealth <= 0);
        if (recipients.Count > 0)
        {
            int divisor = Lawnf.TravelUltimate(33) ? 1 : recipients.Count;
            int shield = (int)(energy * 0.3f / divisor);
            int recovery = (int)(energy * 0.7f / divisor);
            foreach (Plant plant in recipients)
            {
                plant.GetShield(shield);
                if (recovery > 0) plant.Recover(recovery);
            }
        }

        this.SetAttributeCount(0);
        InitText();
    }

    public override void InfluenceByIceShroom()
    {
        this.AddAttributeCount(14);
        TryBeDisable(1f);
        InitText();
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.cyan, () => this.GetAttributeCount().ToString());
    }

}
