using System.Collections.Generic;
using UnityEngine;

public class Prismflower : Attacker
{
    public GameObject prism;

    protected float _portAttackTimer;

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

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        if (board == null) return null;

        Zombie nearest = null;
        float nearestDistanceSquared = rangeX * rangeX;
        foreach (Zombie target in Lawnf.GetAllZombies(board))
        {
            if (!IsBeamTarget(target) || (!anyRow && target.theZombieRow != thePlantRow))
                continue;
            float distanceSquared = ((Vector2)(target.transform.position - transform.position)).sqrMagnitude;
            if (distanceSquared >= nearestDistanceSquared) continue;
            nearest = target;
            nearestDistanceSquared = distanceSquared;
        }
        return nearest;
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        float interval = thePlantAttackInterval > 0f ? thePlantAttackInterval : 1.5f;
        _portAttackTimer += Time.deltaTime;
        if (_portAttackTimer < interval) return;
        _portAttackTimer = 0f;

        if (thePlantType == (int)MixData.PlantType.ElectricOnion)
        {
            // ElectricOnion's authored shoot clip calls AnimShoot for its
            // electric beam. The imported prefab has no pea muzzle.
            if (FindNearestZombieInRange(7f, false) == null) return;
            if (anim != null && anim.isActiveAndEnabled && anim.runtimeAnimatorController != null)
                anim.SetTrigger("shoot");
            else
                AnimShoot();
        }
        else if (FindNearestZombieInRange(14f, false) != null)
        {
            int damage = Port41ContentBootstrap.GetPlantAttackDamage(this, 40);
            Transform muzzle = transform.Find("Shoot") ?? transform.Find("shoot");
            Vector3 origin = muzzle != null ? muzzle.position : transform.position + new Vector3(0.45f, 0.35f, 0f);
            Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, 0, 0, damage);
            GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        }
    }

    public virtual void AttackOtherZombie(Zombie basicZombie, Vector2 center, int damage)
    {
        if (board == null) return;

        var chained = new HashSet<Zombie>();
        foreach (Collider2D contact in Physics2D.OverlapCircleAll(center, 2.8f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(contact, out var target)
                || target == basicZombie || !IsBeamTarget(target) || !chained.Add(target))
                continue;

            CreateLine(center, target.transform.position, 0.1f, Mathf.Clamp(target.theZombieRow, 0, 5));
            target.TakeDamage(0, Mathf.Max(20, damage / 2));
            if (chained.Count >= 4) break;
        }
    }

    private bool IsBeamTarget(Zombie target)
    {
        return target != null && target.board == board && target.theStatus != 1
            && target.theHealth > 0f && !target.isMindControlled && !target.IsAwaitingVisibleEntrance;
    }
    public override void AttributeEvent()
    {
        { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 0, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } }
    }
    public virtual GameObject CreateLine(Vector2 startPosition, Vector2 endPosition, float width = 0.14f, int row = 11)
    {
        GameObject lineGo = prism != null
            ? Object.Instantiate(prism, transform)
            : new GameObject("PrismLine");
        if (prism == null) lineGo.transform.SetParent(transform, false);
        var lr = lineGo.GetComponentInChildren<LineRenderer>(includeInactive: true);
        if (lr == null) lr = lineGo.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.SetPosition(0, new Vector3(startPosition.x, startPosition.y, -0.1f));
        lr.SetPosition(1, new Vector3(endPosition.x, endPosition.y, -0.1f));
        lr.startWidth = width > 0f ? width : 0.14f;
        lr.endWidth = width > 0f ? width * 0.8f : 0.11f;
        if (!lineGo.TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var sg))
            sg = lineGo.AddComponent<UnityEngine.Rendering.SortingGroup>();
        sg.sortingLayerName = $"particle{Mathf.Clamp(row, 0, 5)}";
        CreateParticle.SetParticle(99, endPosition, Mathf.Clamp(row, 0, 5));
        Object.Destroy(lineGo, 0.25f);
        return lineGo;
    }
    public virtual List<Plant> GetOtherPrismflowers()
    {
        var result = new List<Plant>();
        if (GameAPP.theGameStatus != 0 || board == null) return result;
        foreach (var pl in Lawnf.GetAllPlants(board))
        {
            if (pl != null && pl != this && (pl is Prismflower || pl is Tower_electricOnion))
            {
                if (Mathf.Abs(pl.thePlantColumn - thePlantColumn) <= 2 && Mathf.Abs(pl.thePlantRow - thePlantRow) <= 2)
                    result.Add(pl);
            }
        }
        return result;
    }
    public virtual void SearchZombieUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        var hitZ = FindNearestZombieInRange(4.0f, true);
        if (hitZ != null) hitZ.TakeDamage(0, Mathf.Max(10, Port41ContentBootstrap.GetPlantAttackDamage(this, 40) / 10));
    }

    public virtual void AnimShoot()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        Vector2 origin = Port41BulletHelper.GetShootOrigin(transform, transform.Find("Shoot"), new Vector3(0.25f, 0.45f, 0f));
        Collider2D[] cols = Physics2D.OverlapCircleAll(origin, 4f, zombieLayer);
        int nearbyCount = GetOtherPrismflowers().Count;
        int dmg = (int)((1f + 1.5f * nearbyCount) * Port41ContentBootstrap.GetPlantAttackDamage(this, 120));
        if (Lawnf.TravelAdvanced(17)) dmg *= 3;
        Zombie primary = null;
        float best = float.MaxValue;
        foreach (var col in cols)
        {
            if (BulletHitFilter.TryResolveZombie(col, out var z) && IsBeamTarget(z))
            {
                float d = Vector2.Distance(origin, z.transform.position);
                if (d < best) { best = d; primary = z; }
            }
        }
        if (primary == null) primary = FindNearestZombieInRange(7f, true);
        if (primary == null) return;
        CreateLine(origin, primary.transform.position, 0.16f, thePlantRow);
        primary.TakeDamage(0, dmg);
        GameAPP.PlaySound(128, 0.3f, 1f);
        AttackOtherZombie(primary, primary.transform.position, dmg);
    }
}
