using System.Collections.Generic;
using UnityEngine;

public class UltimatePumpkin : SuperPumpkin
{
    protected LittleFly littleFly2;
    protected LittleFly littleFly3;
    protected CherryLittleFly cherryFly1;
    protected CherryLittleFly cherryFly2;
    protected CherryLittleFly cherryFly3;

    public GameObject fly;

    private float generationInterval = 30f;
    private int hypnoChargeLevel;
    private float hypnoTimer;
    private IReadOnlyList<Plant> hypnoNetwork;

    private void OnEnable()
    {
        hypnoNetwork = null;
        EventManager.AddListener_obj(GameEvent.OnPlantCreate, InvalidateHypnoNetwork, this);
        EventManager.AddListener_obj(GameEvent.OnPlantDeath, InvalidateHypnoNetwork, this);
    }

    private void OnDisable()
    {
        EventManager.RemoveListener(GameEvent.OnPlantCreate, InvalidateHypnoNetwork);
        EventManager.RemoveListener(GameEvent.OnPlantDeath, InvalidateHypnoNetwork);
    }

    private void InvalidateHypnoNetwork(object value)
    {
        if (value is Plant plant && plant.board == board && TypeMgr.IsMagnetPlants((MixData.PlantType)plant.thePlantType))
            hypnoNetwork = null;
    }

    protected override void Awake()
    {
        if (transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
        base.Awake();
        isPumpkin = true;
        isNut = true;
    }

    protected override void Start()
    {
        base.Start();
        IFVPumpkin.GiveMagnetShield(this);
        if (thePlantType == (int)MixData.PlantType.UltimatePumpkin || thePlantType == (int)MixData.PlantType.CherryUltimatePumpkin)
        {
            generationInterval = GetGenerationInterval();
            this.SetAttributeCountdown(generationInterval);
        }
    }

    protected override void OnUpdate(float dt)
    {
        RefreshGenerationInterval();
        base.OnUpdate(dt);
        hypnoNetwork ??= MagnetSystem.GetPlants(this);
        int level = 0;
        foreach (var plant in hypnoNetwork)
        {
            if (plant is UltimateHypnoPumpkin hypno && hypno.board == board && hypno.thePlantHealth > 0)
                level = Mathf.Max(level, hypno.HypnoChargeLevel);
        }
        SetHypnoChargeLevel(level);
        if (hypnoChargeLevel > 0)
        {
            hypnoTimer -= dt;
            if (hypnoTimer <= 0f)
            {
                hypnoTimer = UltimateHypnoPumpkin.GetHypnoInterval(hypnoChargeLevel);
                UltimateHypnoPumpkin.HypnoZombie(this, hypnoChargeLevel);
            }
        }
    }

    public virtual void SetHypnoChargeLevel(int level)
    {
        if (hypnoChargeLevel == level) return;
        float nextInterval = UltimateHypnoPumpkin.GetHypnoInterval(level);
        if (hypnoChargeLevel > 0 && level > 0)
            hypnoTimer *= nextInterval / UltimateHypnoPumpkin.GetHypnoInterval(hypnoChargeLevel);
        else
            hypnoTimer = nextInterval;
        hypnoChargeLevel = level;
    }

    public float GetGenerationInterval()
    {
        if (board != null && board.boardTag.isShooting) return 5f;
        return Lawnf.TravelUltimate(UltiBuff.三位一体) ? 15f : 30f;
    }

    public void RefreshGenerationInterval()
    {
        if (thePlantType != (int)MixData.PlantType.UltimatePumpkin && thePlantType != (int)MixData.PlantType.CherryUltimatePumpkin)
            return;
        float nextInterval = GetGenerationInterval();
        if (generationInterval > 0f && !Mathf.Approximately(generationInterval, nextInterval) && attributeCountdown > 0f)
            this.SetAttributeCountdown(attributeCountdown * (nextInterval / generationInterval));
        generationInterval = nextInterval;
    }

    private void SpawnFlySlot(GameObject prefab, ref LittleFly flySlot, ref CherryLittleFly cherrySlot, float offset)
    {
        if (prefab == null || board == null) return;
        if (prefab.TryGetComponent<CherryLittleFly>(out _))
        {
            if (cherrySlot != null) return;
            Vector3 p = (shadow != null ? shadow.transform.position : transform.position)
                + new Vector3(-0.5f, Random.Range(1.3f, 1.5f), 0f);
            var go = Instantiate(prefab, p, Quaternion.identity, board.transform);
            cherrySlot = go.GetComponent<CherryLittleFly>();
            if (cherrySlot != null)
            {
                cherrySlot.theFlyRow = thePlantRow;
                cherrySlot.parentPlant = this;
                cherrySlot.fromType = (MixData.PlantType)thePlantType;
                cherrySlot.positionOffset = offset;
            }
            return;
        }
        if (flySlot != null) return;
        Vector3 pos = (shadow != null ? shadow.transform.position : transform.position)
            + new Vector3(-0.5f, Random.Range(1.3f, 1.5f), 0f);
        var instance = Instantiate(prefab, pos, Quaternion.identity, board.transform);
        if (!instance.TryGetComponent<LittleFly>(out flySlot))
            flySlot = instance.AddComponent<LittleFly>();
        flySlot.theFlyRow = thePlantRow;
        flySlot.parentPlant = this;
        flySlot.fromType = (MixData.PlantType)thePlantType;
        flySlot.positionOffset = offset;
    }

    public override void CreateFly()
    {
        if (GameAPP.theGameStatus != 0 || board == null) return;
        GameObject prefab = GetFly();
        if (prefab == null) return;
        SpawnFlySlot(prefab, ref littleFly, ref cherryFly1, 0f);
        if (Lawnf.TravelUltimate(UltiBuff.三位一体))
        {
            SpawnFlySlot(prefab, ref littleFly2, ref cherryFly2, 0.3f);
            SpawnFlySlot(prefab, ref littleFly3, ref cherryFly3, 0.6f);
        }
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        CancelInvoke(nameof(CreateFly));
        if (littleFly2 != null) littleFly2.Die();
        if (littleFly3 != null) littleFly3.Die();
        if (cherryFly1 != null) cherryFly1.Die();
        if (cherryFly2 != null) cherryFly2.Die();
        if (cherryFly3 != null) cherryFly3.Die();
        base.DieEventMustExecute(reason);
    }

    public override GameObject GetFly()
    {
        if (fly != null) return fly;
        return Resources.Load<GameObject>("plants/pumpkin/ultimatepumpkin/UltimateLittleFly");
    }

    public virtual void Samer()
    {
        if (thePlantType != (int)MixData.PlantType.UltimatePumpkin || board == null || CreatePlant.Instance == null) return;
        var mag = MagnetSystem.GetPlants(this);
        bool keptMultifunctionShell = false;
        foreach (var mp in mag)
        {
            if (mp == null || mp == this || mp.board != board || mp.thePlantType != (int)MixData.PlantType.IFVPumpkin) continue;
            if (!keptMultifunctionShell)
            {
                keptMultifunctionShell = true;
                continue;
            }
            int column = mp.thePlantColumn;
            int row = mp.thePlantRow;
            Vector3 pos = mp.transform.position;
            mp.Die(DieReason.ByMix);
            if (CreatePlant.Instance.SetPlant(column, row, thePlantType, isFreeSet: true) != null)
                CreateParticle.SetParticle(11, pos, row);
        }
    }

    public void Supplement()
    {
        RefreshGenerationInterval();
        if (Lawnf.TravelUltimate(UltiBuff.三位一体))
            CreateFly();
    }

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        base.OnMove(originalColumn, originalRow, newColumn, newRow);
        if (littleFly2 != null) littleFly2.theFlyRow = newRow;
        if (littleFly3 != null) littleFly3.theFlyRow = newRow;
        if (cherryFly1 != null) cherryFly1.theFlyRow = newRow;
        if (cherryFly2 != null) cherryFly2.theFlyRow = newRow;
        if (cherryFly3 != null) cherryFly3.theFlyRow = newRow;
        hypnoNetwork = null;
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0 || CreatePlant.Instance == null) return;
        RefreshGenerationInterval();
        Samer();

        foreach (var p in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (p == null || p.thePlantType != (int)MixData.PlantType.CactusBlover) continue;
            p.Die(DieReason.ByMix);
            var upgraded = CreatePlant.Instance.SetPlant(p.thePlantColumn, p.thePlantRow,
                (int)MixData.PlantType.UltimateFly, isFreeSet: true);
            if (upgraded != null)
            {
                if (this.GetLevel() > 0 && upgraded.TryGetComponent<Plant>(out var upPlant))
                    upPlant.Upgrade(this.GetLevel(), true);
                CreateParticle.SetParticle(11, upgraded.transform.position, p.thePlantRow);
            }
            this.SetAttributeCountdown(generationInterval);
            return;
        }

        for (int col = Mathf.Max(0, thePlantColumn - 1); col <= Mathf.Min(board.columnNum - 1, thePlantColumn + 1); col++)
        {
            for (int row = Mathf.Max(0, thePlantRow - 1); row <= Mathf.Min(board.roadNum - 1, thePlantRow + 1); row++)
            {
                var spawned = CreatePlant.Instance.SetPlant(col, row, (int)MixData.PlantType.UltimateFly, isFreeSet: true);
                if (spawned == null) continue;
                if (this.GetLevel() > 0 && spawned.TryGetComponent<Plant>(out var upPlant))
                    upPlant.Upgrade(this.GetLevel(), true);
                CreateParticle.SetParticle(11, spawned.transform.position, row);
                this.SetAttributeCountdown(generationInterval);
                return;
            }
        }
        this.SetAttributeCountdown(generationInterval);
    }
}
