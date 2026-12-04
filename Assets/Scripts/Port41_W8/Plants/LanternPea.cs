using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LanternPea : Shooter
{
    public class Target { public LanternPea owner; public Zombie zombie; public Target(LanternPea plant) { owner = plant; } }

    public LineRenderer laserPrefab;

    protected float _portAuraTimer;
    protected virtual int TargetCount => 1;

    private readonly List<LineRenderer> beamEffects = new List<LineRenderer>();
    private int activeBeams;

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
        EvolutionFogSystem.RegisterLightPlant(this, 1);
        this.SetAttributeCountdown(0.5f);
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (_portAuraTimer > 0f) _portAuraTimer -= Time.deltaTime;
        if (_portAuraTimer <= 0f)
        {
            _portAuraTimer = 0.5f;
            EvolutionFogSystem.RegisterLightPlant(this, 1);
        }
    }

    protected override GameObject FireShot()
    {
        StartShoot();
        return gameObject;
    }

    public virtual void ActionOnZombie()
    {
        var tz = Lawnf.GetNearestZombie(transform.position, thePlantRow, 8f);
        if (tz != null && tz.theStatus != 1) tz.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 50));
    }
    private IEnumerator AttackZombie(Target target)
    {
        float t = 0f;
        LineRenderer lr = laserPrefab != null ? Instantiate(laserPrefab, transform) : null;
        if (lr != null)
        {
            beamEffects.Add(lr);
            lr.gameObject.SetActive(true);
        }
        while (t < 0.6f && target != null && CheckZombie(target.zombie))
        {
            if (lr != null)
            {
                lr.SetPosition(0, transform.position + new Vector3(0.35f, 0.35f, 0f));
                lr.SetPosition(1, target.zombie.transform.position + new Vector3(0f, 0.4f, 0f));
            }
            target.zombie.TakeSourcedDamage(DamageType.NormalAll, attackDamage, (MixData.PlantType)thePlantType);
            t += 0.2f;
            for (float elapsed = 0f; elapsed < 0.2f;)
            {
                yield return null;
                if (GameAPP.theGameStatus == 0) elapsed += Time.deltaTime;
            }
        }
        FinishBeam(lr);
    }
    public override void AttributeEvent()
    {
        this.SetAttributeCountdown(0.5f);
        float bonus = this.GetExtraState().attributeFloat;
        int count = this.GetAttributeCount() + Mathf.FloorToInt((bonus + 1f) * this.GetLightLevel());
        int lvl = Lawnf.TravelUltimateLevel(48);
        int baseCap = lvl == 2 ? 10000 : (lvl == 1 ? 2000 : 1000);
        int cap = baseCap + Mathf.FloorToInt(baseCap * bonus);
        if (count > cap) count = cap;
        this.SetAttributeCount(count);
        UpdateText();
    }
    private IEnumerator ChargePlant(Plant plant)
    {
        float t = 0f;
        LineRenderer lr = laserPrefab != null ? Instantiate(laserPrefab, transform) : null;
        if (lr != null)
        {
            beamEffects.Add(lr);
            lr.gameObject.SetActive(true);
        }
        while (t < 0.6f && plant != null && plant.thePlantHealth > 0)
        {
            if (lr != null)
            {
                lr.SetPosition(0, transform.position + new Vector3(0.35f, 0.35f, 0f));
                lr.SetPosition(1, plant.transform.position);
            }
            plant.Recover(15);
            if (plant is UltimatePlantern up)
            {
                int energy = Mathf.Min(this.GetAttributeCount(), 500);
                if (energy > 0)
                {
                    this.SetAttributeCount(this.GetAttributeCount() - energy);
                    up.SetAttributeCount(up.GetAttributeCount() + energy);
                    up.OnSuperCharge();
                }
            }
            t += 0.2f;
            for (float elapsed = 0f; elapsed < 0.2f;)
            {
                yield return null;
                if (GameAPP.theGameStatus == 0) elapsed += Time.deltaTime;
            }
        }
        FinishBeam(lr);
    }
    public virtual bool CheckPlant(Plant plant)
    {
        if (plant == null || plant == this) return false;
        if (Mathf.Abs(plant.thePlantColumn - thePlantColumn) <= 1 && Mathf.Abs(plant.thePlantRow - thePlantRow) <= 1)
            return Lawnf.TravelAdvanced(3007) || plant.thePlantHealth < plant.thePlantMaxHealth;
        return false;
    }
    protected virtual bool CheckZombie(Zombie z)
    {
        if (z == null || z.board != board || z.theZombieRow != thePlantRow
            || z.beforeDying || !SearchUniqueZombie(z) || !Lawnf.InLandStatus(z)) return false;

        float x = z.shadow != null ? z.shadow.transform.position.x : z.transform.position.x;
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, null, Vector3.zero);
        return x > origin.x && x <= origin.x + 12f;
    }
    public virtual void EndShoot()
    {
        if (laserPrefab != null && laserPrefab.gameObject.activeSelf) laserPrefab.gameObject.SetActive(false);
    }
    public virtual Zombie GetNearestAvailableZombie(Target currentTarget)
    {
        Zombie best = null;
        float bestD = float.MaxValue;
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (!CheckZombie(z)) continue;
            if (currentTarget != null && currentTarget.zombie == z) continue;
            float d = Vector2.Distance(transform.position, z.transform.position);
            if (d < bestD) { bestD = d; best = z; }
        }
        return best;
    }
    public virtual void HasAnyTarget()
    {
        var tz = Lawnf.GetNearestZombie(transform.position, thePlantRow, 8f);
        if (tz != null && tz.theStatus != 1) tz.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 50));
    }
    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
    public override bool OnClicked(Mouse mouse)
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return false;
        ClearBeams();
        StartShoot();
        return true;
    }

    public virtual bool Shootable()
    {
        if (board == null || activeBeams > 0) return false;
        foreach (Plant plant in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (CheckPlant(plant)) return true;
        }
        return GetNearestAvailableZombie(null) != null;
    }

    public virtual void StartShoot()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive() || activeBeams > 0)
            return;

        var targets = new List<Zombie>();
        foreach (Zombie target in Lawnf.GetAllZombies(board))
        {
            if (CheckZombie(target)) targets.Add(target);
        }
        targets.Sort((left, right) => left.transform.position.x.CompareTo(right.transform.position.x));
        int count = Mathf.Min(TargetCount, targets.Count);
        if (count > 0)
        {
            activeBeams = count;
            for (int i = 0; i < count; i++)
            {
                var target = new Target(this) { zombie = targets[i] };
                StartCoroutine(AttackZombie(target));
            }
            return;
        }

        foreach (Plant plant in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (!CheckPlant(plant)) continue;
            activeBeams = 1;
            StartCoroutine(ChargePlant(plant));
            return;
        }
    }

    private void FinishBeam(LineRenderer effect)
    {
        if (effect != null) Destroy(effect.gameObject);
        beamEffects.Remove(effect);
        activeBeams--;
        if (activeBeams == 0) EndShoot();
    }

    private void ClearBeams()
    {
        StopAllCoroutines();
        foreach (LineRenderer effect in beamEffects)
        {
            if (effect != null) Destroy(effect.gameObject);
        }
        beamEffects.Clear();
        activeBeams = 0;
    }

    private void OnDisable()
    {
        ClearBeams();
        EvolutionFogSystem.UnregisterLightPlant(this);
    }

    protected override GameObject SearchZombie()
    {
        var z = GetNearestAvailableZombie(null);
        return z != null ? z.gameObject : null;
    }
}
