using System.Collections.Generic;
using UnityEngine;

public class IceLaserUmbrella : CornUmbrella
{
    public GameObject lanternShine;
    public GameObject lightPrefab;

    private readonly Dictionary<int, LineRenderer> lineRenderers = new Dictionary<int, LineRenderer>();
    private readonly Dictionary<Zombie, float> aimTimes = new Dictionary<Zombie, float>();
    private readonly HashSet<int> activeBeams = new HashSet<int>();
    private readonly List<Zombie> expiredTargets = new List<Zombie>();
    private readonly List<BoardGrid> litTiles = new List<BoardGrid>();
    private GameObject lanternLight;
    private bool HasCharge => this.GetPlantStatus() == PlantStatus.Raised;

    protected override void Awake()
    {
        if (transform.Find("Shadow") == null)
        {
            var anchor = new GameObject("Shadow");
            anchor.transform.SetParent(transform, false);
        }
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();
        GameAPP.PlaySound(85, .5f, 1f);
        if (lanternShine != null)
            lanternLight = Instantiate(lanternShine, transform.position + Vector3.up * .5f, Quaternion.identity, transform);
        if (litTiles.Count == 0) UpdateLightTiles(thePlantColumn, thePlantRow);
    }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
        LightUpdate(dt);
        if (lanternLight != null)
            lanternLight.transform.position = transform.position + Vector3.up * .5f;
        if (anim != null && anim.runtimeAnimatorController != null)
            PlantShootUpdate();
        else if (thePlantAttackCountDown > 0f)
            thePlantAttackCountDown -= dt;
        else if (SearchZombie() != null)
        {
            AnimShoot();
            thePlantAttackCountDown = Mathf.Max(.1f, thePlantAttackInterval);
        }
    }

    public override void OnCreate(int theColumn, int theRow) => UpdateLightTiles(theColumn, theRow);

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
        => UpdateLightTiles(newColumn, newRow);

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        RemoveLightTiles();
        if (lanternLight != null) Destroy(lanternLight);
        base.DieEventMustExecute(reason);
    }

    private void OnDisable() => RemoveLightTiles();

    private void OnEnable()
    {
        if (board != null && thePlantHealth > 0) UpdateLightTiles(thePlantColumn, thePlantRow);
    }

    private void UpdateLightTiles(int column, int row)
    {
        RemoveLightTiles();
        if (board == null) return;
        GridSystem grid = board.EnsureGridSystem();
        for (int c = column - 1; c <= column + 1; c++)
            for (int r = row - 1; r <= row + 1; r++)
            {
                BoardGrid tile = grid.GetGrid(c, r);
                if (tile == null) continue;
                tile.lightLevel++;
                litTiles.Add(tile);
            }
    }

    private void RemoveLightTiles()
    {
        foreach (var tile in litTiles) tile.lightLevel--;
        litTiles.Clear();
    }

    private Vector2 BeamOrigin => shoot != null ? shoot.position : transform.position + Vector3.up * .5f;

    public virtual List<Zombie> GetZombies()
    {
        var result = new List<Zombie>();
        if (board == null) return result;

        Vector2 origin = BeamOrigin;
        foreach (var target in Lawnf.GetAllZombies(board))
        {
            if (target != null && target.board == board && target.Alive && !target.isMindControlled &&
                !target.IsAwaitingVisibleEntrance && Mathf.Abs(target.theZombieRow - thePlantRow) <= 1 &&
                target.transform.position.x <= origin.x + 10f &&
                (Lawnf.InPcLandStatus(target.theStatus) || TypeMgr.IsAirborneZombie(target)))
                result.Add(target);
        }
        result.Sort((a, b) => ((Vector2)a.transform.position - origin).sqrMagnitude
            .CompareTo(((Vector2)b.transform.position - origin).sqrMagnitude));
        int limit = HasCharge ? 1 : 6;
        if (result.Count > limit) result.RemoveRange(limit, result.Count - limit);
        return result;
    }

    protected override GameObject SearchZombie()
    {
        List<Zombie> targets = GetZombies();
        return targets.Count > 0 ? targets[0].gameObject : null;
    }

    public virtual void LightUpdate() => LightUpdate(Time.deltaTime);

    private void LightUpdate(float dt)
    {
        List<Zombie> targets = GetZombies();
        expiredTargets.Clear();
        foreach (var pair in aimTimes)
            if (!targets.Contains(pair.Key)) expiredTargets.Add(pair.Key);
        foreach (var target in expiredTargets) aimTimes.Remove(target);

        activeBeams.Clear();
        Vector2 origin = BeamOrigin;
        for (int i = 0; i < targets.Count; i++)
        {
            Zombie target = targets[i];
            aimTimes.TryGetValue(target, out float time);
            aimTimes[target] = time + dt;
            if (time < .15f) continue;

            LineRenderer line = GetLineRenderer(i);
            line.gameObject.SetActive(true);
            activeBeams.Add(i);
            line.SetPosition(0, origin);
            line.SetPosition(1, target.TryGetComponent(out Collider2D collider)
                ? collider.bounds.center : target.transform.position);
            line.startWidth = line.endWidth = HasCharge ? .3f : .15f;
        }
        foreach (var pair in lineRenderers)
            if (!activeBeams.Contains(pair.Key) && pair.Value != null) pair.Value.gameObject.SetActive(false);
    }

    private LineRenderer GetLineRenderer(int id)
    {
        if (lineRenderers.TryGetValue(id, out var existing) && existing != null) return existing;
        GameObject beam = lightPrefab != null
            ? Instantiate(lightPrefab, transform)
            : new GameObject("IceLaser");
        if (lightPrefab == null) beam.transform.SetParent(transform, false);
        var line = beam.GetComponentInChildren<LineRenderer>(true) ?? beam.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        lineRenderers[id] = line;
        return line;
    }

    protected override void BlockEffect(Zombie target)
    {
        if (target == null) return;
        target.TakeSourcedDamage(DamageType.Shieldless, 40, (MixData.PlantType)thePlantType);
        target.SetFreeze(UmbrellaPot == null ? 3f : 2f);
    }

    public virtual void AnimShoot()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        List<Zombie> targets = GetZombies();
        if (targets.Count == 0) return;

        bool charged = HasCharge;
        bool shield = Lawnf.TravelAdvanced(AdvBuff.量子护盾);
        Vector2 origin = BeamOrigin;
        foreach (var target in targets)
        {
            int damage = (attackDamage + 20 * Mathf.Clamp(this.GetLightLevel(), 0, 10)) * (charged ? 6 : 1);
            if (shield)
            {
                aimTimes.TryGetValue(target, out float time);
                damage = charged ? damage * 4 : (int)Mathf.Lerp(damage, damage * 4, Mathf.Clamp01(time / 6f));
            }

            var shot = Port41BulletHelper.SpawnBullet(origin.x + Random.Range(-.1f, .1f),
                origin.y + Random.Range(-.1f, .1f), thePlantRow, charged ? 198 : 34,
                (int)BulletMoveWay.Track, damage, thePlantType);
            if (shot != null && shot.TryGetComponent(out Bullet projectile))
            {
                projectile.zombie = target.gameObject;
                projectile.StraightSpeed = Random.Range(9f, 10f);
                projectile.parentPlant = gameObject;
            }
        }
        GameAPP.PlaySound(68, .5f, 1f);

        int energy = Mathf.Clamp(this.GetAttributeCount() + (charged ? -2 : 1), 0, 40);
        this.SetAttributeCount(energy);
        if (energy == 40) this.SetPlantStatus(PlantStatus.Raised);
        if (energy == 0) this.SetPlantStatus(PlantStatus.Default);
        UpdateText();

        bool forceFreeze = HasCharge && Lawnf.TravelAdvanced(AdvBuff.高能射线);
        foreach (var target in aimTimes.Keys)
            if (target != null && target.Alive)
            {
                if (forceFreeze) target.SetFreeze(1f);
                else target.SetCold(5f);
            }
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
}
