using System.Collections.Generic;
using UnityEngine;

public class WaterShulk : Shulkflower
{
    public SpriteRenderer leaf;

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

    protected override GameObject FireShot()
    {
        AttackEffect(Lawnf.GetZombiesByRow(thePlantRow));
        return gameObject;
    }

    protected override void AttackEffect(List<Zombie> zombies)
    {
        if (zombies == null) return;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 90);
        foreach (var z in zombies)
        {
            if (z == null || z.theStatus == 1) continue;
            z.AddfreezeLevel(25);
            z.TakeDamage(0, dmg);
            int pId = Random.Range(0, 3) == 0 ? 32 : 24;
            if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(pId, z.transform.position, z.theZombieRow);
        }
    }
    public virtual void Grab()
    {
        var tz = Lawnf.GetNearestZombie(transform.position, -1, 3f);
        if (tz != null) tz.TakeDamage(0, 80);
    }
    public override void InfluenceByIceShroom()
    {
        Recover(100);
        AttackEffect(Lawnf.GetZombiesByRow(thePlantRow));
    }
    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
    public override void UpdateText()
    {
        base.UpdateText();
        bool active = this.GetAttributeCount() > 0;
        if (leaf != null)
        {
            leaf.enabled = active;
            if (leaf.transform.childCount > 0)
                leaf.transform.GetChild(0).gameObject.SetActive(active);
        }
    }
}
