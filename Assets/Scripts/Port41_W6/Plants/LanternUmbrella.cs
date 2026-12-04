using UnityEngine;

public class LanternUmbrella : CornUmbrella
{
    private float recoverEnergyTimer = 1f;
    private bool lightRegistered;

    public int maxEnergy = 2000;
    private const float ShieldRadius = 2.4f;

    protected float _portAuraTimer;

    protected override void Awake()
    {
        base.Awake();
        if (maxEnergy <= 0) maxEnergy = 2000;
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
        if (attributeCountdown <= 0f) attributeCountdown = 5f;
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override void Update()
    {
        Tick(Time.deltaTime);
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0 || !this.IsPlantActive()) return;
        if (_portAuraTimer > 0f) _portAuraTimer -= dt;
        if (_portAuraTimer <= 0f)
        {
            _portAuraTimer = 0.5f;
            EvolutionFogSystem.RegisterLightPlant(this, 1);
        }
        RecoverEnergyUpdate(dt);
        InterceptProjectiles();
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (this.GetAttributeCount() > 0)
            base.OnTriggerStay2D(collision);
    }

    private void InterceptProjectiles()
    {
        Vector2 center = shadow != null ? shadow.transform.position : transform.position;
        for (int i = board.bulletArray.Count - 1; i >= 0 && this.GetAttributeCount() > 0; i--)
        {
            Bullet incoming = board.bulletArray[i];
            if (incoming == null || !incoming.isZombieBullet
                || incoming.theMovingWay == (int)BulletMoveWay.Throw
                || Mathf.Abs(incoming.theBulletRow - thePlantRow) > 1
                || ((Vector2)incoming.transform.position - center).sqrMagnitude > ShieldRadius * ShieldRadius) continue;

            UseEnergy(incoming.theBulletType == (int)CreateBullet.BulletType.SuperCherry ? 1000 : Mathf.Max(1, incoming.Damage));
            base.Block(incoming);
        }
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveOwner(this);
        EvolutionFogSystem.UnregisterLightPlant(this);
        if (lightRegistered)
        {
            board?.createPlant?.AdjustLightLevel(thePlantColumn, thePlantRow, -1, 1);
            lightRegistered = false;
        }
    }
    public virtual void GetDamage()
    {
        UseEnergy(1);
    }

    protected override int GetDamage(int damage)
    {
        if (damage <= 0) return 0;
        damage = base.GetDamage(damage);
        int absorbed = this.GetAttributeCount() / 5;
        int leftover = damage - absorbed;
        UseEnergy(damage * 5);
        return leftover > 0 ? leftover : 0;
    }

    public override void TakeDamage(int damage)
    {
        if (damage <= 0 || CanIgnoreOrRedirectIncomingDamage(damage)) return;
        int reduced = GetDamage(damage);
        if (reduced > 0) ApplyPostMitigationDamage(reduced);
    }
    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{this.GetAttributeCount()}/{maxEnergy}");
    }
    public override void OnCreate(int theColumn, int theRow)
    {
        if (board == null || board.createPlant == null || lightRegistered) return;
        board.createPlant.AdjustLightLevel(theColumn, theRow, 1, 1);
        lightRegistered = true;
    }
    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        if (lightRegistered)
        {
            board?.createPlant?.AdjustLightLevel(originalColumn, originalRow, -1, 1);
            lightRegistered = false;
        }
        OnCreate(newColumn, newRow);
    }
    public virtual void RecoverEnergyUpdate() => RecoverEnergyUpdate(Time.deltaTime);

    private void RecoverEnergyUpdate(float dt)
    {
        if (GameAPP.theGameStatus != 0) return;
        recoverEnergyTimer -= dt * this.GetAttributeSpeed();
        if (recoverEnergyTimer <= 0f)
        {
            recoverEnergyTimer = 1f;
            int amount = 25 * this.GetLightLevel() * (1 + this.GetLevel()) * (1 + this.GetShootingLevel());
            if (Lawnf.TravelAdvanced(AdvBuff.量子护盾)) amount *= 20;
            if (amount > 0) UseEnergy(-amount);
        }
    }

    public void UseEnergy(int cost)
    {
        int previous = this.GetAttributeCount();
        int energy = Mathf.Clamp(previous - cost, 0, maxEnergy);
        this.SetAttributeCount(energy);
        if (cost > 0)
        {
            if (previous > 0 && energy == 0) recoverEnergyTimer = 5f;
            FlashOnce();
        }
        UpdateText();
    }
}
