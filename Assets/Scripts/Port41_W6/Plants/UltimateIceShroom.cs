using System.Collections.Generic;
using UnityEngine;

public class UltimateIceShroom : Plant
{
    private int cnt;
    private int limit;
    public GameObject spark;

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
        Invoke(nameof(AnimExplode), 0.75f);
    }

    public virtual void AnimExplode() { { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 1800); AoeDamage.MidBomb(transform.position, 2.5f, zombieLayer, thePlantRow, _portDmg, thePlantType); ParticleManager.Instance?.SetParticle(11, transform.position, Mathf.Clamp(thePlantRow, 0, 11)); GameAPP.PlaySound(40, 0.5f, 1f); } } }
    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, 4.5f);
        Zombie target = null;
        foreach (var c in cols)
        {
            if (c != null && c.TryGetComponent<Zombie>(out var z) && Lawnf.InLandStatus(z))
            {
                target = z; break;
            }
        }
        if (spark != null && target != null)
        {
            spark.SetActive(true);
            spark.transform.position = target.transform.position;
        }
        attributeCountdown = Lawnf.TravelAdvanced(38) ? 1f : 2f;
    }
    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        new BoardAction(board).SetDoom(thePlantColumn, thePlantRow, false, position: transform.position, damage: 1800);
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }

    private float GetMultiplier(float a)
    {
        float m = 1.0f + this.GetAttributeCount() * 0.1f;
        return Lawnf.TravelAdvanced(24) ? m * a : m;
    }

    public virtual GameObject AnimShoot()
    {
        if (board == null) return null;
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 1800);
        float radius = Lawnf.TravelAdvanced(38) ? 5.5f : 4f;
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(85, transform.position, thePlantRow);
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, radius))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && Lawnf.InLandStatus(z))
            {
                z.AddfreezeLevel(40);
                z.TakeDamage(0, dmg);
            }
        }
        new BoardAction(board).SetDoom(thePlantColumn, thePlantRow, false, true, transform.position, dmg);
        return gameObject;
    }
}
