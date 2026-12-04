using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;

public class BambooDragon : Shooter
{
    private FireLine fireLine;
    private int fireTick;

    public GameObject fireLinePrefab;
    public GameObject flyingDragonPrefab;
    public SortingGroup particle;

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

    public virtual void EndShooting()
    {
        if (fireLine != null) fireLine.Fade();
        this.SetPlantStatus(PlantStatus.Default);
    }
    public virtual void StartShooting()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (fireLine == null && fireLinePrefab != null)
        {
            Transform muzzle = transform.Find("Shoot") ?? transform.Find("shoot") ?? transform;
            GameObject instance = Instantiate(fireLinePrefab, muzzle.position, Quaternion.identity, transform);
            if (!instance.TryGetComponent(out fireLine))
                Destroy(instance);
        }

        string particleLayer = $"particle{board.VisualRow(thePlantRow)}";
        if (fireLine != null)
        {
            fireLine.theFireRow = thePlantRow;
            fireLine.auto = false;
            if (fireLine.TryGetComponent<SortingGroup>(out var lineGroup))
            {
                lineGroup.sortingLayerName = particleLayer;
                lineGroup.sortAtRoot = true;
            }
            fireLine.InitFireLine();
        }
        if (particle != null) particle.sortingLayerName = particleLayer;
        this.SetPlantStatus(PlantStatus.Raised);
        fireTick = 0;
        if (TryGetComponent<SortingGroup>(out var sg))
        {
            sg.sortingLayerName = $"plant{board.VisualRow(thePlantRow)}";
            sg.sortAtRoot = true;
        }
        if (Lawnf.TravelAdvanced(36)) SummonFlying();
    }
    public virtual void SummonFlying()
    {
        if (GameAPP.theGameStatus != 0) return;
        if (flyingDragonPrefab != null && board != null)
        {
            var go = Instantiate(flyingDragonPrefab, transform.position + new Vector3(0.5f, 0.8f, 0f), Quaternion.identity, board.transform);
            if (go != null && go.TryGetComponent<FlyingDragon>(out var fd))
            {
                fd.plant = this;
                fd.board = board;
            }
        }
    }

    protected override GameObject SearchZombie()
    {
        if (board == null) return null;
        float x = shadow.transform.position.x;
        foreach (var target in Lawnf.GetZombiesByRow(thePlantRow))
            if (SearchUniqueZombie(target) && target.Position.x > x && target.Position.x < x + 8f)
                return target.gameObject;
        return null;
    }

    protected override void OnFixedUpdate()
    {
        if (this.GetPlantStatus() != PlantStatus.Raised || ++fireTick % 10 != 0) return;
        float x = shadow.transform.position.x;
        foreach (var target in Lawnf.GetZombiesByRow(thePlantRow))
        {
            if (!SearchUniqueZombie(target) || target.Position.x <= x || target.Position.x >= x + 8f) continue;
            target.TakeSourcedDamage(DamageType.Explode, attackDamage, (MixData.PlantType)thePlantType);
            target.Warm();
        }
    }
}
