using System.Collections.Generic;
using UnityEngine;

public class WaterShieldshroom : Shieldshroom
{
    public SpriteRenderer iceR;
    public SpriteRenderer waterR;

    protected override void Awake()
    {
        base.Awake();
        isNut = true;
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
        ChangeEnergy(0);
    }

    protected override GameObject FireShot()
    {
        Shoot1();
        return null;
    }

    public override void AnimShield()
    {
        if (board == null || GameAPP.theGameStatus != 0)
            return;

        var hitZombies = new HashSet<Zombie>();
        foreach (var hit in FindStrikeColliders(2.7f))
        {
            if (!TryGetStrikeTarget(hit, out var target) || !hitZombies.Add(target))
                continue;

            ApplyStrike(target, 2f);
            if (this.GetAttributeCount() > 0)
                target.SetFreeze(4f);
            if (target is IRedSignal redSignal)
                redSignal.BreakDown(thePlantColumn, thePlantRow);
        }

        if (hitZombies.Count > 0)
            GameAPP.PlaySound(64, 0.5f, 1f);
    }

    protected void ChangeEnergy(int value)
    {
        int cnt = Mathf.Max(0, this.GetAttributeCount() + value);
        this.SetAttributeCount(cnt);
        bool hasIce = cnt > 0;
        if (waterR != null) waterR.enabled = !hasIce;
        if (iceR != null) iceR.enabled = hasIce;
    }

    public virtual void ChangeEnergy()
    {
        ChangeEnergy(1);
    }

    public virtual void Charge()
    {
        ChangeEnergy();
    }
    protected override int GetDamage(int damage)
    {
        if (this.GetAttributeCount() > 0 && damage > 0)
            return Mathf.Max(1, damage / 2);

        return Mathf.Max(0, damage);
    }

    public override void TakeDamage(int damage)
    {
        base.TakeDamage(GetDamage(damage));
    }

    public virtual void GetDamage()
    {
        GetDamage(0);
    }

    public virtual void InfluenceByBigsnow()
    {
        ChangeEnergy(15);
    }

    public override void InfluenceByIceShroom()
    {
        ChangeEnergy(15);
    }
    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0)
            return null;

        foreach (var hit in FindStrikeColliders(1.35f))
        {
            if (!TryGetStrikeTarget(hit, out var target))
                continue;

            ApplyStrike(target, 0.3f);
            GameAPP.PlaySound(64, 0.5f, 1f);
            if (this.GetAttributeCount() > 0)
            {
                target.SetCold(15f);
                target.AddfreezeLevel(10);
                ChangeEnergy(-1);
            }

            return null;
        }
        return null;
    }

    private Collider2D[] FindStrikeColliders(float width)
    {
        Vector2 origin = shadow != null ? shadow.transform.position : transform.position;
        return Lawnf.GetBoxCollidersFromOrigin(origin + Vector2.right * (width * 0.5f),
            new Vector2(width, 3f), zombieLayer != 0 ? zombieLayer : Physics2D.AllLayers);
    }

    private bool TryGetStrikeTarget(Collider2D hit, out Zombie target)
    {
        return BulletHitFilter.TryResolveZombie(hit, out target) && target.theZombieRow == thePlantRow &&
            SearchUniqueZombie(target) && Lawnf.InLandStatus(target);
    }

    private void ApplyStrike(Zombie target, float knockBack)
    {
        target.KnockBack(knockBack, 1);
        target.TakeSourcedDamage(DamageType.MaxDamage, attackDamage, (MixData.PlantType)thePlantType);
    }
}
