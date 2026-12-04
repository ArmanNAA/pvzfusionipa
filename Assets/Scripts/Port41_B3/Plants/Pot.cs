using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using PlantType = MixData.PlantType;

public class Pot : Plant
{
    public bool carry;
    public bool lowerPot;

    private const float PlantLift = 0.1f;
    private static readonly ConditionalWeakTable<Plant, Pot> IntervalOwners = new ConditionalWeakTable<Plant, Pot>();
    private readonly Dictionary<Plant, (float original, float applied)> buffedPlants
        = new Dictionary<Plant, (float original, float applied)>();
    private readonly List<Plant> leavingPlants = new List<Plant>();
    private Rigidbody2D body;

    protected override void Awake()
    {
        base.Awake();
        isPot = true;
        isShort = true;
        body = GetComponent<Rigidbody2D>();
        SetAttributeCountdown(0.5f);
    }

    public override void TryBeDisable(float duration = 0f, bool force = false)
    {
        base.TryBeDisable(duration, force);
        SetAttributeCountdown(0f);
    }

    public override void TakeDamage(int damage)
    {
        if (attributeCountdown <= 0f) base.TakeDamage(damage);
    }

    public override void TakeDamage(int damage, int damageType)
    {
        if (!carry || damageType == (int)DamageType.Normal) TakeDamage(damage);
    }

    public override void Crashed()
    {
        if (attributeCountdown <= 0f && !TravelRoguePlant.HasCrushProtection(this)) base.Crashed();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (board == null || thePlantHealth <= 0 || GameAPP.theGameStatus != 0) return;

        GridSystem grid = board.gridSystem;
        BoardGrid current = grid?.GetGrid(thePlantColumn, thePlantRow);
        BoardGrid previous = grid?.GetGrid(thePlantColumn - 1, thePlantRow);
        carry = IsCarryingPlant(current);
        if (!carry && previous != null)
        {
            foreach (Plant plant in previous.plants)
            {
                if (plant == null || !TypeConfiguration.HasPlantCategory(plant.thePlantType, PlantCategory.DoubleBoxPlants)) continue;
                carry = true;
                break;
            }
        }

        thePlantSpeed = carry ? 0f : theConstSpeed;
        if (body != null) body.excludeLayers = carry ? LayerMask.GetMask("Plant") : 0;
        RefreshCabbagePotIntervals(current);
    }

    private static bool IsCarryingPlant(BoardGrid tile)
    {
        if (tile == null) return false;
        foreach (Plant occupant in tile.plants)
            if (occupant != null && occupant.thePlantHealth > 0 && !occupant.isPot && !occupant.isLily && !occupant.isFly)
                return true;
        return false;
    }

    internal static float CabbagePotInterval(Plant plant) => (PlantType)plant.thePlantType switch
    {
        PlantType.UltimateMelon or PlantType.UltimateCabbage or PlantType.UltimateLunarCabbage
            or PlantType.ThreeCabbage => 1.5f,
        PlantType.SunCabbage or PlantType.SuperMelon => 3.33f,
        PlantType.Cabbagepult or PlantType.UltimateMelonPuff or PlantType.CornCabbage
            or PlantType.GarlicCabbage or PlantType.CabbageMelon or PlantType.SilverCabbage
            or PlantType.GoldCabbage or PlantType.CabbagePuff or PlantType.IceCabbage
            or PlantType.CabbageSquash or PlantType.FireCabbage => 2f,
        PlantType.DoomCabbage => 10f,
        PlantType.PortalCabbage => 0.67f,
        PlantType.PeaCabbage when plant.board != null && !plant.board.boardTag.isChess && !plant.board.boardTag.isShooting
            => PlantDataManager.GetPlantData(plant.thePlantType).attackInterval * (2f / 3f),
        _ => 0f
    };

    private void RefreshCabbagePotIntervals(BoardGrid tile)
    {
        if (thePlantType != (int)PlantType.CabbagePot || tile == null)
        {
            ResetCabbagePotInterval();
            return;
        }

        foreach (Plant plant in buffedPlants.Keys)
            if (plant == null || plant.thePlantColumn != tile.theColumn || plant.thePlantRow != tile.theRow)
                leavingPlants.Add(plant);
        foreach (Plant plant in leavingPlants) ResetCabbagePotInterval(plant);
        leavingPlants.Clear();

        foreach (Plant plant in tile.plants)
        {
            if (plant == null || plant.thePlantHealth <= 0 || buffedPlants.ContainsKey(plant)) continue;
            float interval = CabbagePotInterval(plant);
            if (interval <= 0f) continue;

            if (IntervalOwners.TryGetValue(plant, out var old)) old.ResetCabbagePotInterval(plant);
            float original = plant.thePlantAttackInterval;
            if (Mathf.Approximately(original, interval))
            {
                float configured = PlantDataManager.GetPlantData(plant.thePlantType).attackInterval;
                if (configured > 0f) original = configured;
            }

            IntervalOwners.Add(plant, this);
            buffedPlants.Add(plant, (original, interval));
            plant.thePlantAttackInterval = interval;
        }
    }

    public void ResetCabbagePotInterval(Plant plant = null)
    {
        if (!ReferenceEquals(plant, null))
        {
            RestoreInterval(plant);
            buffedPlants.Remove(plant);
            return;
        }

        foreach (Plant occupant in buffedPlants.Keys) RestoreInterval(occupant);
        buffedPlants.Clear();
    }

    private void RestoreInterval(Plant plant)
    {
        if (!buffedPlants.TryGetValue(plant, out var change)) return;
        IntervalOwners.Remove(plant);
        if (plant != null && Mathf.Approximately(plant.thePlantAttackInterval, change.applied))
            plant.thePlantAttackInterval = change.original;
    }

    public virtual void UniqueEffect(int theColumn, int theRow)
    {
        BoardGrid tile = board?.gridSystem?.GetGrid(theColumn, theRow);
        if (tile == null) return;

        switch ((PlantType)thePlantType)
        {
            case PlantType.SuperCaltropPot:
            case PlantType.CornPot:
                int butterRoll = thePlantType == (int)PlantType.SuperCaltropPot && Lawnf.TravelAdvanced(AdvBuff.滑滑梯) ? 1 : 2;
                foreach (Plant plant in tile.plants)
                    if (plant != null && plant != this) plant.GetExtraState().butterP = butterRoll;
                break;
            case PlantType.MelonPot:
                foreach (Plant plant in tile.plants)
                    if (plant != null && plant != this) plant.melonSputter = plant is not PeaCabbage;
                break;
            case PlantType.CabbagePot:
                RefreshCabbagePotIntervals(tile);
                break;
        }
    }

    private void LiftOccupants(BoardGrid tile, float amount)
    {
        if (tile == null) return;
        foreach (Plant plant in tile.plants)
        {
            if (plant == null || plant == this || plant.isPot || plant.isLily) continue;
            plant.transform.position += Vector3.up * amount;
        }
    }

    private bool HasOtherPot(BoardGrid tile)
    {
        if (tile == null) return false;
        foreach (Plant plant in tile.plants)
            if (plant != null && plant != this && plant.isPot && plant.thePlantHealth > 0)
                return true;
        return false;
    }

    public override void OnCreate(int theColumn, int theRow)
    {
        BoardGrid tile = board?.gridSystem?.GetGrid(theColumn, theRow);
        LiftOccupants(tile, PlantLift);
        UniqueEffect(theColumn, theRow);
    }

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        var grid = board?.gridSystem;
        BoardGrid original = grid?.GetGrid(originalColumn, originalRow);
        BoardGrid next = grid?.GetGrid(newColumn, newRow);
        if (original != null && original.boxType == BoxType.Water) LiftOccupants(original, -PlantLift);
        ClearTileEffects(original);
        if (!HasOtherPot(next)) LiftOccupants(next, PlantLift);
        UniqueEffect(newColumn, newRow);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        BoardGrid tile = board?.gridSystem?.GetGrid(thePlantColumn, thePlantRow);
        LiftOccupants(tile, -PlantLift);
        ClearTileEffects(tile);
    }

    private void ClearTileEffects(BoardGrid tile)
    {
        ResetCabbagePotInterval();
        if (tile == null) return;
        PlantType type = (PlantType)thePlantType;
        foreach (Plant plant in tile.plants)
        {
            if (plant == null || plant == this) continue;
            if (type == PlantType.MelonPot)
                plant.melonSputter = false;
            else if (type is PlantType.CornPot or PlantType.SuperCaltropPot)
                plant.GetExtraState().butterP = 4;
        }
    }

    private void OnDisable() => ResetCabbagePotInterval();
}
