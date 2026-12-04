using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class UltimatePlantern : Plantern
{
    public GameObject laserPrefab;
    public SpriteRenderer ultimateLight;

    private const float PulseInterval = 3f;
    private const int SuperChargeThreshold = 10000;
    private const int SuperChargeLimit = 100000;
    private readonly List<BoardGrid> litTiles = new List<BoardGrid>();
    private readonly HashSet<Zombie> pulseTargets = new HashSet<Zombie>();
    private readonly List<GameObject> previews = new List<GameObject>();
    private BoardGrid lightCenter;
    private bool deathStarted;
    private bool deathEffectStarted;
    private Coroutine collapse;

    protected override void Update()
    {
        base.Update();
        if (deathStarted || board == null) return;

        RefreshLight();
    }

    public override void AttributeEvent()
    {
        if (board == null) return;
        this.SetAttributeCountdown(PulseInterval);

        Vector2 origin = (shadow != null ? shadow.transform.position : transform.position) + Vector3.up * 0.5f;
        int damage = attackDamage * (Mathf.Max(0, this.GetLightLevel()) + 1);
        if (Lawnf.TravelUltimate(UltiBuff.以暴制暴)) damage *= 3;

        pulseTargets.Clear();
        foreach (var hit in Physics2D.OverlapCircleAll(origin, 2.5f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target) || target.board != board ||
                !target.Alive || target.isMindControlled || target.IsAwaitingVisibleEntrance ||
                target.theStatus == (int)ZombieStatus.Miner_digging ||
                Mathf.Abs(target.theZombieRow - thePlantRow) > 1 || !pulseTargets.Add(target))
                continue;

            target.AddfreezeLevel(30);
            target.SetCold(15f);
            target.TakeSourcedDamage(DamageType.NormalAll, damage, (MixData.PlantType)thePlantType);
        }

        if (pulseTargets.Count == 0) return;
        pulseTargets.Clear();
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        ParticleManager.Instance?.SetParticle((int)ParticleType.IceBallExplode, origin, thePlantRow);
    }

    public override void Die(int reason = 0)
    {
        if (deathStarted) return;
        deathStarted = true;
        RemoveLight();
        base.Die(reason);
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (reason == DieReason.ByMix) return;
        if (board == null || deathEffectStarted) return;
        deathEffectStarted = true;
        Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
        board.boardAction.CreateFreeze(origin + Vector3.up * 0.5f);
        board.TempAddLightLevel(10f, Lawnf.TravelUltimate(UltiBuff.万籁俱寂) ? 30 : 10);
    }

    public void Shrink()
    {
        if (GameAPP.theGameStatus != 0 || board == null || collapse != null || ultimateLight == null) return;
        this.SetPlantStatus(PlantStatus.UltimatePlantern_shrink);
        this.SetAttributeCount(SuperChargeLimit);
        collapse = StartCoroutine(Collapse());
    }
    protected override void OnFixedUpdate()
    {
        if (board == null || !this.IsPlantActive() || this.GetPlantStatus() != PlantStatus.Raised) return;
        AttributeEvent();
        int count = this.GetAttributeCount();
        this.SetAttributeCount(count + count / 2000);
        OnSuperCharge();
        UpdateText();
    }

    public virtual void OnSuperCharge()
    {
        if (ultimateLight == null || this.GetPlantStatus() == PlantStatus.UltimatePlantern_shrink) return;
        int count = this.GetAttributeCount();
        if (count <= SuperChargeThreshold)
        {
            ultimateLight.enabled = false;
            if (this.GetPlantStatus() == PlantStatus.Raised)
                this.SetPlantStatus(PlantStatus.Default);
            return;
        }
        bool wasRaised = this.GetPlantStatus() == PlantStatus.Raised;
        float t = Mathf.Clamp01((count - SuperChargeThreshold) / (float)(SuperChargeLimit - SuperChargeThreshold));
        this.SetPlantStatus(PlantStatus.Raised);
        ultimateLight.transform.localScale = Vector3.one * (t * 5.9f + 0.1f);
        Color c = ultimateLight.color;
        c.a = t;
        ultimateLight.color = c;
        ultimateLight.enabled = true;
        UnitVisualEffectBridge.GetOrAdd(ultimateLight.gameObject).SetBrightness(t * 3f);
        if (t >= 1f && wasRaised) Shrink();
    }

    private IEnumerator Collapse()
    {
        GameAPP.PlaySound(95, .5f, 1f);
        Transform light = ultimateLight.transform;
        Vector3 center = light.position;
        float scale = light.localScale.x;
        var tick = new WaitForSeconds(.008f);
        while (scale > .1f)
        {
            yield return tick;
            if (GameAPP.theGameStatus != 0) continue;
            scale = Mathf.Max(.1f, scale - .04f);
            light.localScale = Vector3.one * scale;
            var eligible = new List<Zombie>();
            foreach (var target in Lawnf.GetAllZombies(board))
                if (target != null && target.Alive && !target.isMindControlled &&
                    !TypeMgr.IsBossZombie(target.theZombieType))
                    eligible.Add(target);

            if (eligible.Count > 0)
            {
                Zombie target = eligible[Random.Range(0, eligible.Count)];
                var type = (ZombieType)target.theZombieType;
                Vector2 position = target.transform.position;
                if (GameAPP.preZombiePrefab[target.theZombieType] != null)
                    previews.Add(CreateZombie.CreateZombiePreview(type, Color.white, transform, position));
                target.Die(1);
            }

            foreach (var preview in previews)
            {
                if (preview == null) continue;
                preview.transform.position = Vector3.MoveTowards(preview.transform.position, center, .1f);
                preview.transform.Rotate(0f, 0f, 8f);
                preview.transform.localScale *= .95f;
            }
        }
        ClearPreviews();
        GameAPP.PlaySound(41, .5f, 1f);
        ParticleManager.Instance?.SetParticle(ParticleType.IceDoomSplat, center, 11, lim: false);
        for (int i = 0; i < 100; i++)
        {
            while (GameAPP.theGameStatus != 0) yield return null;
            light.localScale = Vector3.one * Mathf.Min(40f, light.localScale.x + .4f);
            foreach (var target in Lawnf.GetAllZombies(board))
                if (target != null && target.Alive && !target.isMindControlled)
                    target.TakeSourcedDamage(DamageType.MaxDamage, 1000000, (MixData.PlantType)thePlantType);
            yield return tick;
        }

        ultimateLight.enabled = false;
        collapse = null;
        Die((int)DieReason.ByMix);
    }

    private void ClearPreviews()
    {
        foreach (var preview in previews)
            if (preview != null) Destroy(preview);
        previews.Clear();
    }

    public void ResetLightLevel1() => board?.AddLightLevel(-10);
    public void ResetLightLevel2() => board?.AddLightLevel(-30);

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{this.GetAttributeCount()}");
    }

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(PulseInterval);
        if (ultimateLight != null && ultimateLight.TryGetComponent(out SortingGroup sorting))
        {
            sorting.sortAtRoot = true;
            sorting.sortingLayerName = "particle11";
        }
        if (thePlantMaxHealth <= 0) thePlantMaxHealth = 300;
        if (thePlantHealth <= 0) thePlantHealth = thePlantMaxHealth;
    }

    protected override void Start()
    {
        base.Start();
        this.SetAttributeCountdown(PulseInterval);
        if (lanternLight != null) lanternLight.SetActive(true);
        RefreshLight();
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        RemoveLight();
        EventManager.RemoveOwner(this);
        EvolutionFogSystem.UnregisterLightPlant(this);
    }

    private void OnDisable()
    {
        RemoveLight();
        if (collapse != null) StopCoroutine(collapse);
        collapse = null;
        ClearPreviews();
    }

    private void RefreshLight()
    {
        GridSystem grid = board != null ? board.gridSystem ?? board.EnsureGridSystem() : null;
        BoardGrid center = grid?.GetGrid(thePlantColumn, thePlantRow);
        if (center == lightCenter) return;

        RemoveLight();
        if (center == null) return;
        lightCenter = center;
        for (int column = thePlantColumn - 1; column <= thePlantColumn + 1; column++)
        {
            for (int row = thePlantRow - 1; row <= thePlantRow + 1; row++)
            {
                BoardGrid tile = grid.GetGrid(column, row);
                if (tile == null) continue;
                tile.lightLevel++;
                litTiles.Add(tile);
            }
        }
    }

    private void RemoveLight()
    {
        foreach (var tile in litTiles)
            tile.lightLevel--;
        litTiles.Clear();
        lightCenter = null;
    }
}
