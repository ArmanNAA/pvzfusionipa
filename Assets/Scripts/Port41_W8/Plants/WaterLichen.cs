using System.Collections.Generic;
using UnityEngine;

public class WaterLichen : Lichen
{
    public List<SpriteRenderer> _spriteRenderers = new List<SpriteRenderer>();
    public List<Sprite> _waters = new List<Sprite>();
    public List<Sprite> _ices = new List<Sprite>();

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
    }

    protected void ChangeEnergy(int value)
    {
        int cnt = Mathf.Max(0, this.GetAttributeCount() + value);
        this.SetAttributeCount(cnt);
        if (_spriteRenderers != null)
        {
            for (int i = 0; i < _spriteRenderers.Count; i++)
            {
                var sr = _spriteRenderers[i];
                if (sr == null) continue;
                if (cnt > 0 && _ices != null && i < _ices.Count && _ices[i] != null)
                    sr.sprite = _ices[i];
                else if (_waters != null && i < _waters.Count && _waters[i] != null)
                    sr.sprite = _waters[i];
            }
        }
    }

    public virtual void ChangeEnergy()
    {
        ChangeEnergy(1);
    }

    public virtual void Charge()
    {
        ChangeEnergy();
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

    protected override void AnimShoot()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        bool charged = this.GetAttributeCount() > 0;
        int dmg = attackDamage;
        foreach (Zombie zombie in zombieList)
        {
            if (!Lawnf.InLandStatus(zombie)) continue;
            if (charged)
            {
                zombie.SetCold(15f);
                zombie.AddfreezeLevel(10);
                zombie.TakeSourcedDamage(DamageType.Shieldless, dmg * 2, (MixData.PlantType)thePlantType);
            }
            else
            {
                zombie.TakeSourcedDamage(DamageType.Shieldless, dmg, (MixData.PlantType)thePlantType);
            }
        }
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        if (charged) ChangeEnergy(-1);
    }
}
