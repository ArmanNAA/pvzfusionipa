using System.Collections.Generic;
using UnityEngine;

public class SeaPot : Pot
{
    public List<BoardGrid> affectedGrids = new List<BoardGrid>();
    private bool lastWaterState;
    private BoardGrid waterOrigin;

    public GameObject waterObj;

    protected override void Awake()
    {
        base.Awake();
        isPot = true;
        isShort = true;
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
    }

    public virtual void AddWaterToSurrounding()
    {
        if (board == null) return;
        var gs = board.gridSystem ?? board.EnsureGridSystem();
        var origin = gs?.GetGrid(thePlantColumn, thePlantRow);
        if (origin == null) return;
        if (lastWaterState && waterOrigin != origin) RemoveWaterFromSurrounding();
        affectedGrids ??= new List<BoardGrid>();
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                var g = gs.GetGrid(thePlantColumn + dx, thePlantRow + dy);
                if (g != null && affectedGrids.TryAddUnique(g))
                {
                    g.waterLevel++;
                }
            }
        }
        waterOrigin = origin;
        lastWaterState = true;
    }

    public virtual void CheckSurroundingWater()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        var gridSystem = board.gridSystem ?? board.EnsureGridSystem();
        var origin = gridSystem?.GetGrid(thePlantColumn, thePlantRow);
        bool nearWater = origin != null && HasNearbyWater();
        if (waterObj != null && waterObj.activeSelf != nearWater)
            waterObj.SetActive(nearWater);
        if (lastWaterState && (!nearWater || waterOrigin != origin))
            RemoveWaterFromSurrounding();
        if (nearWater && !lastWaterState)
            AddWaterToSurrounding();
    }
    private bool HasNearbyWater()
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (board.GetBoxType(thePlantColumn + dx, thePlantRow + dy) == BoxType.Water)
                    return true;
            }
        }
        return false;
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        RemoveWaterFromSurrounding();
        EventManager.RemoveOwner(this);
        EvolutionFogSystem.UnregisterLightPlant(this);
        if (board != null)
            AoeDamage.SmallBomb(transform.position, 2.0f, LayerMask.GetMask("Zombie"), thePlantRow, Port41ContentBootstrap.GetPlantAttackDamage(this, 300), thePlantType);
    }
    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        if (board != null)
        {
            PotEffects.CabbagePotEffect(this);
            PotEffects.MelonPotEffect(this);
        }
        Recover(20);
    }
    protected override void OnUpdate()
    {
        CheckSurroundingWater();
    }

    public virtual void RemoveWaterFromSurrounding()
    {
        lastWaterState = false;
        waterOrigin = null;
        if (affectedGrids == null) return;
        foreach (var grid in affectedGrids)
        {
            if (grid != null && grid.waterLevel > 0) grid.waterLevel--;
        }
        affectedGrids.Clear();
    }

    private void OnDisable()
    {
        RemoveWaterFromSurrounding();
        if (waterObj != null)
            waterObj.SetActive(false);
    }
}
