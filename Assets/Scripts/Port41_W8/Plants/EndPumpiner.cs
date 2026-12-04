using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public class EndPumpiner : Pumpiner
{
    private const int ScanIntervalMilliseconds = 1000;
    private const float IntakeRadius = 5f;
    private const int DamageLimit = 1000;
    private static readonly ConditionalWeakTable<Board, List<MixData.PlantType>> BoardStorage = new();

    private MixData.PlantType lastPlacedPlant = (MixData.PlantType)(-1);
    private bool scanning;

    protected override bool RejectsOccupiedCell => false;

    protected override void Awake()
    {
        base.Awake();
        uncrashable = true;
        this.SetAttributeCount(1);
    }

    protected override void Start()
    {
        BindStorage();
        base.Start();
        if (IsSuperRandom)
        {
            var ultimates = Lawnf.GetUltimatePlants();
            if (ultimates.Count > 0 && ultimates.GetRandom() is Plant reward)
                Add((MixData.PlantType)reward.thePlantType, ignoreStack: true);
        }
        GetCards();
    }

    private void BindStorage()
    {
        if (board == null) return;

        var shared = BoardStorage.GetOrCreateValue(board);
        if (ReferenceEquals(shared, contains)) return;

        shared.AddRange(contains);
        contains = shared;
    }

    public override bool Add(MixData.PlantType thePlantType, bool ignoreStack = false, bool fromPumpiner = false)
    {
        BindStorage();
        if (!base.Add(thePlantType, ignoreStack, fromPumpiner)) return false;

        if (!fromPumpiner) GetShield(thePlantMaxHealth / 16);
        return true;
    }

    public override void TakeDamage(int damage) => base.TakeDamage(Mathf.Min(damage, DamageLimit));

    public override void Crashed() => FlashOnce();

    internal override bool TryTakeCard(MixData.PlantType type)
    {
        if (!base.TryTakeCard(type)) return false;

        OnRemove();
        return true;
    }

    public virtual void AutoPlacePlant()
    {
        if (board == null || board.createPlant == null) return;

        var available = new List<Plant>();
        var placementCounts = new Dictionary<MixData.PlantType, int>();
        foreach (var basePlant in Lawnf.GetPlants(MixData.PlantType.EnderPumpkin, board))
        {
            if (basePlant == null || basePlant.thePlantHealth <= 0) continue;

            Plant occupant = Lawnf.Get1x1Plants(basePlant.thePlantColumn, basePlant.thePlantRow)
                .Find(plant => plant != null && plant.thePlantHealth > 0 && plant != basePlant
                    && !plant.isPot && !plant.isLily && !plant.isPumpkin && !plant.isFly);
            if (occupant == null)
            {
                available.Add(basePlant);
            }
            else if (contains.Contains((MixData.PlantType)occupant.thePlantType))
            {
                var type = (MixData.PlantType)occupant.thePlantType;
                placementCounts.TryGetValue(type, out int count);
                placementCounts[type] = count + 1;
            }
        }

        var nextType = lastPlacedPlant;
        int mostPlaced = 0;
        foreach (var count in placementCounts)
        {
            if (count.Value <= mostPlaced) continue;
            nextType = count.Key;
            mostPlaced = count.Value;
        }
        foreach (var location in available)
        {
            if (!contains.Contains(nextType)) break;
            if (board.createPlant.SetPlant(location.thePlantColumn, location.thePlantRow,
                (int)nextType, isFreeSet: true) == null)
                continue;

            lastPlacedPlant = nextType;
            TryTakeCard(nextType);
        }
    }

    public virtual void ChangePlant()
    {
        if (board == null || board.createPlant == null || !Lawnf.TravelAdvanced(AdvBuff.自动化升级)
            || !Lawnf.TravelAdvanced(AdvBuff.堆叠升级) || GameAPP.plantPrefab[(int)MixData.PlantType.EnderPumpkin] == null)
            return;

        var pumpkin = Lawnf.Get1x1Plants(thePlantColumn, thePlantRow)
            .Find(plant => plant != null && plant.thePlantHealth > 0 && plant.thePlantType == (int)MixData.PlantType.Pumpkin);
        if (pumpkin == null) return;

        pumpkin.Die(2);
        board.createPlant.SetPlant(thePlantColumn, thePlantRow, (int)MixData.PlantType.EnderPumpkin, isFreeSet: true);
    }

    public virtual async void GetCards()
    {
        if (board == null || scanning) return;

        scanning = true;
        var token = this.GetCancellationTokenOnDestroy();
        try
        {
            do
            {
                if (this == null || thePlantHealth <= 0 || board == null || Board.Instance != board) return;
                if (GameAPP.theGameStatus != 0) continue;

                foreach (var contact in Physics2D.OverlapCircleAll(transform.position, IntakeRadius, LayerMask.GetMask("UI")))
                {
                    if (contact == null || !contact.TryGetComponent<DroppedCard>(out var card)
                        || !card.gameObject.activeInHierarchy || !card.isAvailable || card.isPickUp
                        || card.fromPumpiner || card.fallByBoss || (int)card.theSeedType < 0
                        || !Add((MixData.PlantType)card.theSeedType))
                        continue;

                    Vector3 position = card.transform.position;
                    card.Consume();
                    ParticleManager.Instance?.SetParticle(11, position, Mathf.Clamp(thePlantRow, 0, 11));
                }
                if (!Lawnf.TravelAdvanced(AdvBuff.自动化升级)) continue;

                FeedMachineNut();
                AutoPlacePlant();
                ChangePlant();
            }
            while (!await UniTask.Delay(ScanIntervalMilliseconds, cancellationToken: token).SuppressCancellationThrow());
        }
        finally
        {
            scanning = false;
        }
    }

    private void FeedMachineNut()
    {
        SuperMachineNut weakest = null;
        foreach (var plant in Lawnf.GetPlants(MixData.PlantType.SuperMachineNut, board))
        {
            if (plant is SuperMachineNut nut && nut.thePlantHealth > 0
                && (weakest == null || nut.thePlantHealth < weakest.thePlantHealth))
                weakest = nut;
        }
        if (weakest == null) return;

        var cardTypes = new HashSet<MixData.PlantType>(contains);
        int remaining = 5;
        foreach (var type in cardTypes)
        {
            if (!IsIronCard(type) || !TryTakeCard(type)) continue;

            weakest.UseItem(default, null);
            if (--remaining == 0) break;
        }
    }

    private static bool IsIronCard(MixData.PlantType type)
    {
        switch (type)
        {
            case MixData.PlantType.BucketPlant:
            case MixData.PlantType.HelmetPlant:
            case MixData.PlantType.JackboxPlant:
            case MixData.PlantType.PickaxePlant:
            case MixData.PlantType.MachineShardPlant:
            case MixData.PlantType.SuperMachineShardPlant:
            case MixData.PlantType.PortalPlant:
                return true;
            default:
                return false;
        }
    }

    public virtual void OnRemove()
    {
        shieldHealth = Mathf.Max(0, shieldHealth - thePlantMaxHealth / 16);
        UpdateText();
    }
}
