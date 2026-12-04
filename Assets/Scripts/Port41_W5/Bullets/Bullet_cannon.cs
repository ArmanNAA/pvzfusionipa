using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using PlantType = MixData.PlantType;
using Random = UnityEngine.Random;

public class Bullet_cannon : Bullet
{
    private bool targetedFlight;
    private bool descending;
    private int laneCount;
    private bool landed;

    private const int CobShell = 65;
    private const int FireShell = 68;
    private const int IceShell = 69;
    private const int MelonShell = 73;
    private const int GoldMelonShell = 83;
    private const int UltimateIceShell = 84;
    private const int UltimateExplosiveShell = 166;

    internal void LaunchAt(Vector2 target, int rows)
    {
        targetPosition = target;
        laneCount = rows;
        targetedFlight = true;
        descending = false;
        theExistTime = 0f;
        Vx = 0f;
        Vy = rows * 1.5f;
        if (transform.childCount > 0)
            transform.GetChild(0).rotation = Quaternion.Euler(0f, 0f, -90f);
        if (TryGetComponent<Collider2D>(out var collider)) collider.enabled = false;
    }

    protected override void Update()
    {
        if (!targetedFlight)
        {
            base.Update();
            return;
        }
        if (GameAPP.theGameStatus != 0 || hasHitTarget) return;

        float previousAge = theExistTime;
        theExistTime += Time.deltaTime;
        Vector3 position = transform.position;
        if (!descending && theExistTime >= 1f)
        {
            position.y += Vy * Mathf.Max(0f, 1f - previousAge);
            position.x = targetPosition.x;
            descending = true;
            Vy = laneCount * -3f;
            if (transform.childCount > 0)
                transform.GetChild(0).rotation = Quaternion.Euler(0f, 0f, 90f);
            position.y += Vy * (theExistTime - 1f);
        }
        else
        {
            position.y += Vy * Time.deltaTime;
        }

        if (descending && position.y <= targetPosition.y)
        {
            position.y = targetPosition.y;
            transform.position = position;
            ResolveLobbedImpact(null);
            return;
        }
        transform.position = position;
    }

    protected override void FixedUpdate()
    {
        // An aimed shell passes above the board before it drops onto the selected tile.
        if (!targetedFlight) base.FixedUpdate();
    }

    public override void InitData()
    {
        base.InitData();
        landed = false;
        if (shadow != null) shadow.SetActive(false);
        if (TryGetComponent<Collider2D>(out var col)) col.enabled = false;
    }

    public void FireDoomAction()
    {
        FireDoomAction(transform.position, Damage);
    }

    private void FireDoomAction(Vector2 center, int damage)
    {
        var struck = new HashSet<Zombie>();
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, 5f, zombieLayer))
            if (BulletHitFilter.TryResolveZombie(hit, out var zombie) && !zombie.isMindControlled && struck.Add(zombie))
                zombie.TakeSourcedDamage(DamageType.Carred, damage, fromType);
    }

    protected virtual bool CannonEffect() => false;

    public override void HitLand()
    {
        if (landed || IsDestructionRequested) return;
        landed = true;
        if (!CannonEffect() && Board.Instance is Board field && field != null)
            ResolveCannonBlast(field, transform.position);
        Die();
    }

    private void ResolveCannonBlast(Board field, Vector3 center)
    {
        bool melon = theBulletType == MelonShell || theBulletType == GoldMelonShell;
        if (!melon)
        {
            ScreenShake.TriggerShake(0.15f);
            GameAPP.PlaySound(41, 0.5f, 1f);
        }

        var targets = new HashSet<Zombie>();
        var plants = new HashSet<Plant>();
        var gridItems = new HashSet<GridItem>();
        int layers = LayerMask.GetMask("Zombie", "Plant", "TorchWood", "Ladder", "Default");
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, 2f, layers))
        {
            if (BulletHitFilter.TryResolveZombie(hit, out var zombie))
            {
                if (!zombie.isMindControlled && Mathf.Abs(zombie.theZombieRow - theBulletRow) <= 1)
                    targets.Add(zombie);
            }
            else if (hit.TryGetComponent<Plant>(out var plant) && !plant.isPot && !plant.isPumpkin)
                plants.Add(plant);
            else if (!melon && hit.TryGetComponent<GridItem>(out var item) &&
                Mathf.Abs(item.theItemRow - theBulletRow) <= 1 && gridItems.Add(item))
            {
                if (item is FreezedPlant frozen) frozen.TakeDamage(Damage, null);
                else if (item.theItemType == GridItemType.Ladder) item.Die();
            }
        }

        var particles = ParticleManager.Instance;
        bool canFuse = !field.boardTag.disableSummonZombie || field.enermyCount > 0;
        switch (theBulletType)
        {
            case MelonShell:
            case GoldMelonShell:
                particles?.Spawn(theBulletType == GoldMelonShell ? ParticleType.MelonSplat_gold : ParticleType.MelonSplat,
                    center, theBulletRow);
                HitTargets(targets, Damage, DamageType.NormalAll);
                break;
            case CobShell:
            case FireShell:
            case IceShell:
                particles?.Spawn(ParticleType.CannonSplat, center, theBulletRow, setLayer: false);
                HitTargets(targets, Damage, DamageType.Carred, theBulletType == FireShell,
                    theBulletType == IceShell);
                if (canFuse && theBulletType != CobShell)
                    FusePlants(field, plants, theBulletType == FireShell ? PlantType.Jalapeno : PlantType.IceShroom);
                break;
            case UltimateIceShell:
                particles?.Spawn(ParticleType.CannonSplat, center, theBulletRow, setLayer: false);
                HitTargets(targets, Lawnf.TravelUltimate(UltiBuff.中心爆破) ? Lawnf.ToInt(4L * Damage) : Damage, DamageType.Carred);
                field.boardAction.SetDoom(0, 0, false, (Vector2)center, Damage,
                    new List<DoomEffect> { DoomEffectType.FullScreen, DoomEffectType.Freeze, DoomEffectType.PercentHealthDamage },
                    fromType: fromType, particleType: ParticleType.IceDoom);
                if (canFuse) FusePlants(field, Lawnf.GetAllPlants(field), PlantType.IceShroom, PlantType.DoomShroom);
                break;
            case UltimateExplosiveShell:
                particles?.Spawn(ParticleType.CannonSplat, center, theBulletRow, setLayer: false);
                HitTargets(targets, Damage, DamageType.Carred, heat: true);
                LaunchPopcorn(field, Mathf.Max(6, targets.Count), center);
                if (canFuse)
                {
                    bool overload = Lawnf.TravelUltimate(UltiBuff.超载);
                    foreach (Plant plant in plants)
                    {
                        if (plant == null || plant.thePlantHealth <= 0) continue;
                        if (overload && (PlantType)plant.thePlantType is PlantType.CherryBomb or PlantType.Jalapeno)
                            Overload(field, plant);
                        else
                            FusePlant(field, plant, PlantType.CherryBomb, PlantType.Jalapeno);
                    }
                }
                break;
            case 66:
            case 67:
                break;
            default:
                field.boardAction.CreateCherryExplode(center, theBulletRow, damage: Damage, fromType: (int)fromType);
                particles?.Spawn(ParticleType.CannonSplat, center, theBulletRow);
                break;
        }
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }

    private void HitTargets(HashSet<Zombie> targets, int damage, DamageType damageType, bool heat = false, bool freeze = false)
    {
        foreach (Zombie zombie in targets)
        {
            if (zombie == null) continue;
            if (heat) zombie.SetEmbered();
            zombie.TakeSourcedDamage(damageType, damage, fromType);
            if (freeze) zombie.SetFreeze(5f);
        }
    }

    private static void FusePlants(Board field, IEnumerable<Plant> plants, PlantType first, PlantType fallback = (PlantType)(-1))
    {
        foreach (Plant plant in plants)
            if (plant != null && !plant.isPot && !plant.isPumpkin)
                FusePlant(field, plant, first, fallback);
    }

    private static void FusePlant(Board field, Plant plant, PlantType first, PlantType fallback)
    {
        int ingredient = MixData.TryGetMix(plant.thePlantType, (int)first, out _) ? (int)first : (int)fallback;
        if (ingredient == (int)first || (ingredient >= 0 && MixData.TryGetMix(plant.thePlantType, ingredient, out _)))
            field.createPlant?.SetPlant(plant.thePlantColumn, plant.thePlantRow, ingredient, allowSpecialSeed: true);
    }

    private void LaunchPopcorn(Board field, int count, Vector3 center)
    {
        GameObject prefab = Resources.Load<GameObject>("plants/cobcannon/ultimateexplodecannon/PopCorn");
        if (prefab == null) return;
        int damage = Lawnf.TravelUltimate(UltiBuff.爆米花) ? Lawnf.ToInt(3L * (Damage / 2)) : Damage / 2;
        for (int i = 0; i < count; i++)
        {
            GameObject spawned = Instantiate(prefab, center, Quaternion.identity, field.transform);
            if (spawned.TryGetComponent<CannonExplodeSplat>(out var popcorn))
            {
                popcorn.board = field;
                popcorn.row = theBulletRow;
                popcorn.damage = damage;
                popcorn.fromType = fromType;
            }
            if (spawned.TryGetComponent<Rigidbody2D>(out var body))
                body.velocity = new Vector2(Random.Range(-2f, 2f), Random.Range(2f, 5f));
            if (spawned.TryGetComponent<SortingGroup>(out var sorting))
                sorting.sortingLayerName = $"bullet{field.VisualRow(theBulletRow)}";
        }
    }

    private void Overload(Board field, Plant plant)
    {
        bool cherry = plant.thePlantType == (int)PlantType.CherryBomb;
        Vector3 center = plant.shadow != null ? plant.shadow.transform.position : plant.transform.position;
        plant.Die((int)(cherry ? DieReason.ByMix : DieReason.ByDisMix));
        var visual = ParticleManager.Instance?.Spawn(ParticleType.Doom_fire, center, 11);
        if (visual != null && GameAPP.config?.distablexplodeFlash == true && visual.TryGetComponent<Particle_doom>(out var flash))
            flash.HideSprite();

        int damage = Lawnf.ToInt(18L * Damage);
        var source = fromType;
        int impactRow = theBulletRow;
        FireDoomAction(center, damage);
        var delay = field.GetComponent<DelayAction>() ?? field.gameObject.AddComponent<DelayAction>();
        Action blast = () =>
        {
            if (field == null) return;
            if (cherry)
            {
                Vector2 position = (Vector2)center + new Vector2(Random.Range(-2f, 2f), 0.5f + Random.Range(-2f, 2f));
                int row = Mouse.Instance != null ? Mouse.Instance.GetRowFromY(position.y) : impactRow;
                field.boardAction.CreateCherryExplode(position, row, damage: damage, fromType: (int)source);
                return;
            }
            for (int row = 0; row < field.roadNum; row++)
                field.boardAction.CreateFireLine(row, damage, fix: true, shake: false, fromType: (int)source);
        };
        for (int i = 0; i < 10; i++) delay.SetAction(blast, i * 0.2f);
    }

    protected override void HitZombie(GameObject zombie)
    {
        HitLand();
    }
}
