using System.Collections.Generic;
using UnityEngine;

public class UltimateHugeNut : WallNut
{
    private static readonly HashSet<int> ObsidianTypes = new HashSet<int>
    {
        1173, 906, 931, 240, 913, 977, 997, 946, 927, 925, 990
    };

    private float cd;
    private float temperMultiplier = 1f;
    private readonly Dictionary<Plant, int> observedHealth = new Dictionary<Plant, int>();
    private readonly List<Plant> healthSample = new List<Plant>();

    public int TemperDamage
    {
        get
        {
            float sum = 0f;
            foreach (var p in Lawnf.GetAllPlants())
            {
                if (p == null || !ObsidianTypes.Contains(p.thePlantType)) continue;
                sum += Mathf.Max(1, Lawnf.MultiplyPercent(p.thePlantHealth, 0.1f));
            }
            int dmg = (int)(sum * temperMultiplier);
            return Lawnf.TravelUltimate(53) ? dmg * 2 : dmg;
        }
    }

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
        EventManager.RemoveListenerOnZombieTakeDamage(OnZombieTakeDamageHandler);
        EventManager.AddListenerOnZombieTakeDamage(OnZombieTakeDamageHandler, this);
        EventManager.AddListener_obj(GameEvent.OnPlantInjured, OnPlantTakeDamageObj, this);
        EventManager.AddListener_obj(GameEvent.OnPlantRecover, OnPlantRecoverObj, this);
        EventManager.AddListener_obj(GameEvent.OnPlantCreate, RememberPlantHealth, this);
        EventManager.AddListener_obj(GameEvent.OnPlantDeath, ForgetPlantHealth, this);
        foreach (var plant in Lawnf.GetAllPlants(board))
            RememberPlantHealth(plant);
    }

    private void OnZombieTakeDamageHandler(DamageInfo info)
    {
        if ((int)info.thePlantType == thePlantType || info.zombie == null || info.zombie.board != board) return;
        if (!ObsidianTypes.Contains((int)info.thePlantType)) return;
        Vector2 pos = (Vector2)info.zombie.transform.position + Vector2.up * 0.7f;
        GetEnergy(300, pos, true);
    }

    private void OnPlantTakeDamageObj(object obj)
    {
        if (obj is Plant plant) ApplyHealthDelta(plant, healing: false);
    }

    private void OnPlantRecoverObj(object obj)
    {
        if (obj is Plant plant) ApplyHealthDelta(plant, healing: true);
    }

    private void RememberPlantHealth(object value)
    {
        if (value is Plant plant && plant != null && plant.board == board && ObsidianTypes.Contains(plant.thePlantType))
            observedHealth[plant] = Mathf.Min(plant.thePlantHealth, plant.thePlantMaxHealth);
    }

    private void ForgetPlantHealth(object value)
    {
        if (value is Plant plant) observedHealth.Remove(plant);
    }

    private void ApplyHealthDelta(Plant plant, bool healing)
    {
        if (plant == null || plant.board != board || !ObsidianTypes.Contains(plant.thePlantType)) return;
        int current = Mathf.Min(plant.thePlantHealth, plant.thePlantMaxHealth);
        if (!observedHealth.TryGetValue(plant, out int previous))
        {
            observedHealth[plant] = current;
            return;
        }
        int delta = healing ? current - previous : previous - current;
        if (delta <= 0) return;

        observedHealth[plant] = current;
        GetEnergy(delta, (Vector2)plant.transform.position + Vector2.up * 0.7f, true);
    }

    public override void AttributeEvent()
    {
        { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 0, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } }
    }

    public virtual void CreateTemp() => CreateTemp((Vector2)transform.position + Vector2.up * 0.7f);

    public virtual void CreateTemp(Vector2 position)
    {
        if (this == null || board == null) return;
        ParticleManager.Instance?.SetParticle(155, position, 11);
        int dmg = TemperDamage;
        foreach (var hit in Physics2D.OverlapCircleAll(position, 1.5f, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(hit, out var z) && z != null && !z.isMindControlled && Lawnf.InLandStatus(z))
            {
                z.TakeSourcedDamage(DamageType.Normal, dmg, (MixData.PlantType)thePlantType);
                break;
            }
        }
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveOwner(this);
        if (board != null)
            AoeDamage.BigBomb(transform.position, 3.2f, LayerMask.GetMask("Zombie"), thePlantRow, 1800, thePlantType);
    }

    public virtual void GetEnergy() => GetEnergy(300, (Vector2)transform.position + Vector2.up * 0.7f, true);

    public void GetEnergy(int value, Vector2 position, bool hasCD = true)
    {
        int next = System.Math.Min(thePlantMaxHealth, this.GetAttributeCount() + GetValue(value));
        if (next >= 300)
        {
            next -= 300;
            if (!hasCD || cd <= 0f)
            {
                cd = 0.02f;
                CreateTemp(position);
            }
        }
        this.SetAttributeCount(next);
        UpdateText();
    }

    public override void InfluenceByIceShroom()
    {
        GetMultiplier(0.25f);
    }
    public override void InfluenceByJalapeno()
    {
        GetMultiplier(0.25f);
    }
    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
    protected override void OnFixedUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        cd = Mathf.Max(0f, cd - Time.fixedDeltaTime);
        if (TravelRogueManager.IsLevel) return;

        // The port publishes healing events in Travel Rogue. Observe recovery elsewhere.
        healthSample.AddRange(observedHealth.Keys);
        foreach (Plant plant in healthSample)
            ApplyHealthDelta(plant, healing: true);
        healthSample.Clear();
    }
    public virtual void OnPlantRecover()
    {
        if (this == null) return;
        GetEnergy();
    }
    public virtual void OnPlantTakeDamage()
    {
        if (this == null) return;
        GetEnergy();
        GetValue(1);
    }
    public virtual void OnZombieTakeDamage()
    {
        if (this == null) return;
        GetEnergy();
    }
    public virtual void TryUseEnergy()
    {
        CreateTemp();
    }

    public void GetMultiplier(float value)
    {
        if (this == null) return;
        if (GameAPP.theGameStatus != 0) return;
        temperMultiplier = Mathf.Max(1f, temperMultiplier + value);
    }

    private int GetValue(int value)
    {
        return Mathf.Max(1, value / Mathf.Max(1, Lawnf.GetPlantCount(thePlantType, board)));
    }
}

