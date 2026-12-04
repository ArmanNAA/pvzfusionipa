using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Tower_electricOnion : TowerPlant
{
    public float attackTimer;
    public float attackInterval;
    public GameObject prism;

    private Tower_electricOnion transportTarget;
    private int transportCount;
    private Vector2 ShootPosition => shoot != null ? shoot.position : transform.position;

    protected override void Awake()
    {
        base.Awake();
        SetSpeed(1f);
        this.SetAttributeCountdown(1.5f);
    }

    protected override bool Shootable() => false;

    public override void Shoot()
    {
        if (this.GetPlantStatus() == PlantStatus.Default)
            SearchZombieUpdate();
    }

    public override void AttributeEvent()
    {
        if (this.GetPlantStatus() == PlantStatus.Default)
            SearchZombieUpdate();
        this.SetAttributeCountdown(1.5f);
    }

    public virtual void SearchZombieUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0 ||
            this.GetPlantStatus() != PlantStatus.Default) return;

        Vector2 origin = ShootPosition;
        Zombie nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (var collider in Physics2D.OverlapCircleAll(origin, 4f, zombieLayer))
        {
            if (!collider.TryGetComponent<Zombie>(out var zombie) ||
                Mathf.Abs(zombie.theZombieRow - thePlantRow) > 2 || !SearchUniqueZombie(zombie)) continue;

            float distance = (GetHitPosition(zombie) - origin).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearest = zombie;
                nearestDistance = distance;
            }
        }
        if (nearest == null) return;

        var neighbors = GetOtherPrismflowers();
        targetZombie = nearest;
        transportCount = neighbors.Count;
        this.SetPlantStatus(PlantStatus.Prism_shoot);
        foreach (var neighbor in neighbors)
        {
            var onion = (Tower_electricOnion)neighbor;
            onion.transportTarget = this;
            onion.SetPlantStatus(PlantStatus.Prism_shoot);
            onion.SetAttributeCountdown(1.4f);
        }

        GameAPP.PlaySound(127, 0.4f, 1f);
        foreach (var neighbor in neighbors)
            ((Tower_electricOnion)neighbor).BeginShot();
        BeginShot();
    }

    private void BeginShot()
    {
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("shoot");
        else
        {
            AnimShoot();
            EndTransportShot();
        }
    }

    public virtual List<Plant> GetOtherPrismflowers()
    {
        var result = new List<Plant>();
        if (board == null) return result;
        foreach (var candidate in Lawnf.GetPlants(thePlantType, board))
        {
            if (candidate is Tower_electricOnion onion && onion != this && onion.thePlantHealth > 0 &&
                onion.GetPlantStatus() == PlantStatus.Default &&
                Mathf.Abs(onion.thePlantColumn - thePlantColumn) <= 2 &&
                Mathf.Abs(onion.thePlantRow - thePlantRow) <= 2)
                result.Add(onion);
        }
        return result;
    }

    public override void AnimShoot()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;

        if (targetZombie != null)
        {
            Zombie primary = targetZombie;
            targetZombie = null;
            Vector2 hitPosition = GetHitPosition(primary);
            DrawLine(ShootPosition, hitPosition, Mathf.Min(0.25f, transportCount * 0.05f),
                Mathf.Max(thePlantRow, primary.theZombieRow));
            CreateParticle.SetParticle(99, hitPosition, primary.theZombieRow);
            GameAPP.PlaySound(128, 0.3f, 1f);

            int basic = (int)(attackDamage * basicDamage);
            int damage = (int)(basic * (1f + 1.5f * transportCount));
            primary.TakeSourcedDamage(DamageType.Shieldless, damage, (MixData.PlantType)thePlantType);
            if (upgradeType != TowerUpgradeType.BranchB)
                AttackOtherZombie(primary, hitPosition, upgradeType == TowerUpgradeType.BranchA ? damage : damage / 3);
        }
        else if (transportTarget != null)
        {
            DrawLine(ShootPosition, transportTarget.ShootPosition, 0f,
                Mathf.Max(thePlantRow, transportTarget.thePlantRow));
        }

        transportTarget = null;
        transportCount = 0;
    }

    internal void EndTransportShot()
    {
        this.SetPlantStatus(PlantStatus.Default);
        targetZombie = null;
        transportTarget = null;
        transportCount = 0;
    }

    public virtual void AttackOtherZombie(Zombie basicZombie, Vector2 center, int damage)
    {
        if (board == null || basicZombie == null) return;

        var source = (MixData.PlantType)thePlantType;
        var hit = new HashSet<Zombie>();
        foreach (var collider in Physics2D.OverlapCircleAll(center, 2f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(collider, out var zombie) || zombie == basicZombie ||
                zombie.board != board || zombie.theHealth <= 0f || !SearchUniqueZombie(zombie) || !hit.Add(zombie))
                continue;

            Vector2 end = GetHitPosition(zombie);
            DrawLine(center, end, 0f, Mathf.Max(basicZombie.theZombieRow, zombie.theZombieRow));
            CreateParticle.SetParticle(99, end, zombie.theZombieRow);
            zombie.TakeSourcedDamage(DamageType.Shieldless, damage, source);
        }
    }

    private static Vector2 GetHitPosition(Zombie zombie) => zombie.Position + Vector2.up * 0.8f;

    private void DrawLine(Vector2 start, Vector2 end, float width, int row)
    {
        var line = CreateLine(start, end, width);
        if (line == null) return;
        var sorting = line.GetComponent<SortingGroup>();
        sorting.sortingLayerName = $"particle{row}";
    }

    public virtual GameObject CreateLine(Vector2 startPosition, Vector2 endPosition, float width = 0f)
    {
        if (prism == null) return null;
        var line = Instantiate(prism, board.transform);
        if (!line.TryGetComponent<SortingGroup>(out _))
            line.AddComponent<SortingGroup>();
        foreach (var renderer in line.GetComponentsInChildren<LineRenderer>(true))
        {
            renderer.useWorldSpace = true;
            renderer.positionCount = 2;
            renderer.SetPosition(0, startPosition);
            renderer.SetPosition(1, endPosition);
            renderer.startWidth += width;
            renderer.endWidth += width;
        }
        Destroy(line, 0.5f);
        return line;
    }

    public override void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        switch (towerUpgradeType)
        {
            case TowerUpgradeType.Upgraded:
                AddDamage(0.5f);
                break;
            case TowerUpgradeType.BranchB:
                AddDamage(3f);
                break;
        }
        base.Upgrade(towerUpgradeType);
    }
}
