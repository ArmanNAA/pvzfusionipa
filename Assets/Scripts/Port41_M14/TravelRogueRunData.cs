using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

[Serializable]
public class TravelRogueRunData
{
    public const int benchCapacity = 9;
    public const int cardsPerUpgrade = 3;
    public int stageCount;
    public TravelRogueDifficulty difficulty;
    public int nodeIndex;
    public int shopLevel;
    public bool openingShop;
    public bool shopLocked;
    public int nextId;
    public int encounterDifficulty;
    public List<int> encounterChoices = new List<int>();
    public int winStreak;
    public int health;
    public int maxHealth;
    public bool homeEnteredThisRound;
    public bool lostMowerThisRound;
    public int roundMowerCount;
    public int mowerUsedAtRoundStart;
    public TravelRogueIncomeData lastIncome;
    public List<TravelRogueDamageRecord> damageReport = new List<TravelRogueDamageRecord>();
    public PlantType damageLeader;
    public int spawnPlanNode;
    public RandomZombieType spawnRoute;
    public List<TravelRogueSpawnWaveData> spawnPlan = new List<TravelRogueSpawnWaveData>();
    public List<ZombieType> spawnTypes = new List<ZombieType>();
    public List<ZombieType> spawnAllowed = new List<ZombieType>();
    public List<TravelRogueSpawnPlanData> spawnPlans = new List<TravelRogueSpawnPlanData>();
    public TravelRoguePhase phase;
    public List<TravelRogueCardData> cards = new List<TravelRogueCardData>();
    public List<TravelRogueCardData> offers = new List<TravelRogueCardData>();
    public List<TravelRogueCardData> choices = new List<TravelRogueCardData>();
    public List<TravelRogueEquipmentId> inventory = new List<TravelRogueEquipmentId>();
    public List<TravelRogueEquipmentId> items = new List<TravelRogueEquipmentId>();
    public int freeRefreshes;
    public TravelRogueItemChoiceData itemChoice;
    public List<HexType> hexes = new List<HexType>();
    public List<HexType> futuresHexes = new List<HexType>();
    public List<HexType> hexChoices = new List<HexType>();
    public List<HexType> hexRefreshedChoices = new List<HexType>();
    public TravelRogueHexState hexState;
    public int draftStage;
    public List<int> stagesWithHex = new List<int>();
    public List<TravelRogueGiftData> gifts = new List<TravelRogueGiftData>();
    public int giftDropNode;
    public int giftDropCount;
    public TravelRogueEquipmentBattleState equipmentBattle;
    public TravelRogueInvestmentState investmentState;
    public TravelRoguePrismaticInvestmentState prismaticInvestmentState;
    public int cardEquipmentUseNode;
    public List<string> cardFreeSunUses = new List<string>();
    public List<string> cardFreeCooldownUses = new List<string>();
    public List<string> inventorySources = new List<string>();

    public IEnumerable<TravelRogueCardData> ActiveCards => cards != null ? cards.Where(c => c != null && !c.reserve && c.slot >= 0 && c.slot < CardLimit).OrderBy(c => c.slot) : Enumerable.Empty<TravelRogueCardData>();
    public IEnumerable<TravelRogueCardData> BenchCards => cards != null ? cards.Where(c => c != null && c.reserve && c.slot >= 0 && c.slot < BenchLimit).OrderBy(c => c.slot) : Enumerable.Empty<TravelRogueCardData>();
    public int BenchLimit => investmentState != null ? investmentState.BenchLimit : 9;
    public int CardLimit => Math.Min(14, shopLevel + 5);
    public bool HasOverflowCards => OverflowCards.Any();
    public IEnumerable<TravelRogueCardData> OverflowCards => cards != null ? cards.Where(c => c != null && c.slot >= (c.reserve ? BenchLimit : CardLimit)).OrderBy(c => c.slot) : Enumerable.Empty<TravelRogueCardData>();

    public TravelRogueRunData()
    {
    }
    public void AddInventory(TravelRogueEquipmentId id, string source = null)
    {
        if (id == TravelRogueEquipmentId.None) return;
        if (inventory == null) inventory = new List<TravelRogueEquipmentId>();
        if (inventorySources == null) inventorySources = new List<string>();
        NormalizeInventorySources();
        inventory.Add(id);
        inventorySources.Add(string.IsNullOrEmpty(source) ? Guid.NewGuid().ToString("N") : source);
    }
    public void AddInventoryRange(IReadOnlyList<TravelRogueEquipmentId> equipment, IReadOnlyList<string> sources)
    {
        if (equipment == null) return;
        for (int i = 0; i < equipment.Count; i++)
        {
            string s = (sources != null && i < sources.Count) ? sources[i] : null;
            AddInventory(equipment[i], s);
        }
    }
    private void AddReceivedCard(TravelRogueCardData card)
    {
        if (card == null) return;
        if (cards == null) cards = new List<TravelRogueCardData>();
        if (card.id <= 0) card.id = ++nextId;
        int active = FirstEmptySlot(false);
        if (active >= 0) { card.reserve = false; card.slot = active; }
        else
        {
            int bench = FirstEmptySlot(true);
            card.reserve = true;
            card.slot = bench >= 0 ? bench : BenchLimit;
        }
        cards.Add(card);
        AutoMergeCards();
        NormalizeCardSlots();
    }
    public void AutoMergeCards()
    {
        if (cards == null) return;
        bool merged = true;
        while (merged)
        {
            merged = false;
            var group = cards
                .Where(c => c != null && c.quality < TravelRogueConfig.maxCardQuality)
                .GroupBy(c => (c.plant, c.quality))
                .FirstOrDefault(g => g.Count() >= cardsPerUpgrade);
            if (group != null)
            {
                var ids = group.OrderBy(c => c.reserve ? 1 : 0).ThenBy(c => c.slot).Take(cardsPerUpgrade).Select(c => c.id).ToArray();
                if (MergeCardTriple(ids[0], ids[1], ids[2]))
                    merged = true;
            }
        }
    }
    public string AvailableCardEquipmentUse(TravelRogueCardData card, TravelRogueEquipmentId id)
    {
        if (card == null || card.equipment == null) return null;
        card.EnsureEquipmentSources();
        var used = CardEquipmentUses(id);
        if (used == null) return null;
        for (int i = 0; i < card.equipment.Count; i++)
        {
            if (card.equipment[i] == id)
            {
                string src = card.equipmentSources[i];
                if (!used.Contains(src)) return src;
            }
        }
        return null;
    }
    public bool CanReceiveCard(TravelRogueCardData card)
    {
        if (card == null || cards?.Contains(card) == true) return false;
        if (WouldMergeCard(card)) return true;
        return FirstEmptySlot(false) >= 0 || FirstEmptySlot(true) >= 0;
    }
    public TravelRogueCardData CardAt(bool reserve, int slot)
    {
        if (cards == null) return null;
        for (int i = 0; i < cards.Count; i++)
        {
            var c = cards[i];
            if (c != null && c.reserve == reserve && c.slot == slot) return c;
        }
        return null;
    }
    public float CardEquipmentAuraMultiplier(TravelRogueEquipmentId id)
    {
        if (cards == null) return 1f;
        int stacks = 0;
        foreach (var c in ActiveCards)
        {
            if (c?.equipment == null) continue;
            for (int i = 0; i < c.equipment.Count; i++)
                if (c.equipment[i] == id) stacks++;
        }
        if (stacks <= 0) return 1f;
        return id == TravelRogueEquipmentId.MiniSunII || id == TravelRogueEquipmentId.ChargedBatteryII
            ? Mathf.Pow(0.85f, stacks) : 1f;
    }
    private List<string> CardEquipmentUses(TravelRogueEquipmentId id)
    {
        if (cardEquipmentUseNode != nodeIndex)
        {
            cardEquipmentUseNode = nodeIndex;
            cardFreeSunUses?.Clear();
            cardFreeCooldownUses?.Clear();
        }
        if (id == TravelRogueEquipmentId.MiniSunII)
            return cardFreeSunUses ?? (cardFreeSunUses = new List<string>());
        if (id == TravelRogueEquipmentId.ChargedBatteryII)
            return cardFreeCooldownUses ?? (cardFreeCooldownUses = new List<string>());
        return null;
    }
    public int CardValue(TravelRogueCardData card)
    {
        if (card == null) return 0;
        int q = Mathf.Clamp(card.quality, 1, TravelRogueConfig.maxCardQuality);
        var cfg = TravelRogueConfig.Instance;
        int raw = card.purchaseCost > 0 ? card.purchaseCost : (cfg != null ? cfg.CardPrice(TravelRogueManager.PlantGroup(card.plant), q) : 100 * q);
        float ratio = cfg != null && cfg.sellRatio > 0f ? cfg.sellRatio : 0.7f;
        return Mathf.Max(1, Mathf.RoundToInt(raw * ratio));
    }
    public bool ConsumeCardEquipmentUse(TravelRogueCardData card, TravelRogueEquipmentId id)
    {
        string avail = AvailableCardEquipmentUse(card, id);
        if (string.IsNullOrEmpty(avail)) return false;
        CardEquipmentUses(id)?.Add(avail);
        return true;
    }
    private int FirstEmptySlot(bool reserve)
    {
        int limit = reserve ? (TravelRogueManager.Instance != null ? TravelRogueManager.Instance.CurrentBenchLimit : BenchLimit) : CardLimit;
        for (int i = 0; i < limit; i++)
        {
            if (CardAt(reserve, i) == null) return i;
        }
        return -1;
    }
    public bool ForceReceiveCard(TravelRogueCardData card)
    {
        if (card == null || cards?.Contains(card) == true) return false;
        AddReceivedCard(card);
        return true;
    }
    public static TravelRoguePlantData Fuse(IEnumerable<TravelRoguePlantData> materials, out List<TravelRogueEquipmentId> returned, out List<string> returnedSources)
    {
        returned = new List<TravelRogueEquipmentId>();
        returnedSources = new List<string>();
        if (materials == null) return null;
        var list = materials.Where(m => m != null).ToList();
        if (list.Count == 0) return null;
        var matNodes = list.SelectMany(m => m.materials != null && m.materials.Count > 0
            ? m.materials.Where(x => x != null).Select(x => x.Copy())
            : Enumerable.Empty<TravelRoguePlantMaterial>()).ToList();
        int quality = matNodes.Count > 0 ? TravelRoguePlantData.FusionQuality(matNodes) : list.Max(m => m.quality);
        var eq = new List<TravelRogueEquipmentId>();
        var src = new List<string>();
        var ult = new List<string>();
        foreach (var m in list)
        {
            if (m.equipment != null)
            {
                for (int i = 0; i < m.equipment.Count; i++)
                {
                    var s = (m.equipmentSources != null && i < m.equipmentSources.Count) ? m.equipmentSources[i] : string.Empty;
                    if (eq.Count < 3)
                    {
                        eq.Add(m.equipment[i]);
                        src.Add(s);
                    }
                    else
                    {
                        returned.Add(m.equipment[i]);
                        returnedSources.Add(s);
                    }
                }
            }
            if (m.ultimateSources != null)
            {
                foreach (var u in m.ultimateSources)
                    if (!string.IsNullOrEmpty(u) && !ult.Contains(u)) ult.Add(u);
            }
        }
        return new TravelRoguePlantData
        {
            quality = Mathf.Clamp(quality, 1, TravelRogueConfig.maxCardQuality),
            equipment = eq,
            equipmentSources = src,
            ultimateSources = ult,
            materials = matNodes,
            combat = TravelRogueEquipmentPlantState.Fuse(list)
        };
    }
    public bool HasHex(HexType hex)
    {
        return hexes != null && hexes.Contains(hex);
    }
    public string InventorySourceAt(int index)
    {
        NormalizeInventorySources();
        return (index >= 0 && index < inventorySources.Count) ? inventorySources[index] : string.Empty;
    }
    public bool MergeCardTriple(int firstId, int secondId, int thirdId)
    {
        if (cards == null) return false;
        var a = cards.FirstOrDefault(c => c != null && c.id == firstId);
        var b = cards.FirstOrDefault(c => c != null && c.id == secondId);
        var c = cards.FirstOrDefault(c2 => c2 != null && c2.id == thirdId);
        if (a == null || b == null || c == null || a == b || a == c || b == c) return false;
        if (a.plant != b.plant || a.plant != c.plant || a.quality != b.quality || a.quality != c.quality) return false;
        if (a.quality >= TravelRogueConfig.maxCardQuality) return false;

        var triple = new[] { a, b, c };
        var target = triple.OrderBy(x => x.reserve ? 1 : 0).ThenBy(x => x.slot).First();
        var eq = new List<TravelRogueEquipmentId>();
        var src = new List<string>();
        foreach (var item in triple)
        {
            item.EnsureEquipmentSources();
            for (int i = 0; i < item.equipment.Count; i++)
            {
                eq.Add(item.equipment[i]);
                src.Add(item.equipmentSources[i]);
            }
        }
        target.quality = Mathf.Min(TravelRogueConfig.maxCardQuality, target.quality + 1);
        target.purchaseCost += (triple.Where(x => x != target).Sum(x => x.purchaseCost));
        target.equipment = eq;
        target.equipmentSources = src;
        foreach (var item in triple)
            if (item != target) cards.Remove(item);
        NormalizeEquipment();
        NormalizeCardSlots();
        return true;
    }
    public bool MoveCard(bool fromReserve, int fromSlot, bool toReserve, int toSlot)
    {
        var source = CardAt(fromReserve, fromSlot);
        if (source == null || toSlot < 0) return false;
        int dstLimit = toReserve ? (TravelRogueManager.Instance != null ? TravelRogueManager.Instance.CurrentBenchLimit : BenchLimit) : CardLimit;
        if (toSlot >= dstLimit) return false;
        var target = CardAt(toReserve, toSlot);
        if (target == source) return true;
        if (target != null)
        {
            target.reserve = fromReserve;
            target.slot = fromSlot;
        }
        source.reserve = toReserve;
        source.slot = toSlot;
        return true;
    }
    public void NormalizeCardSlots()
    {
        if (cards == null) return;
        int aIdx = 0;
        int bIdx = 0;
        foreach (var c in cards.Where(x => x != null && !x.reserve).OrderBy(x => x.slot).ToList())
            c.slot = aIdx++;
        foreach (var c in cards.Where(x => x != null && x.reserve).OrderBy(x => x.slot).ToList())
            c.slot = bIdx++;
    }
    public void NormalizeEquipment()
    {
        NormalizeInventorySources();
        if (cards == null) return;
        for (int c = 0; c < cards.Count; c++)
        {
            var card = cards[c];
            if (card == null) continue;
            card.EnsureEquipmentSources();
            if (card.equipment.Count > 3)
            {
                var kept = TravelRogueEquipmentCatalog.KeptIndices(card.equipment);
                var nextEq = new List<TravelRogueEquipmentId>();
                var nextSrc = new List<string>();
                for (int i = 0; i < card.equipment.Count; i++)
                {
                    if (kept.Contains(i))
                    {
                        nextEq.Add(card.equipment[i]);
                        nextSrc.Add(card.equipmentSources[i]);
                    }
                    else
                    {
                        AddInventory(card.equipment[i], card.equipmentSources[i]);
                    }
                }
                card.equipment = nextEq;
                card.equipmentSources = nextSrc;
            }
        }
    }
    public void NormalizeInventorySources()
    {
        if (inventory == null) inventory = new List<TravelRogueEquipmentId>();
        if (inventorySources == null) inventorySources = new List<string>();
        while (inventorySources.Count < inventory.Count)
            inventorySources.Add(Guid.NewGuid().ToString("N"));
        while (inventorySources.Count > inventory.Count)
            inventorySources.RemoveAt(inventorySources.Count - 1);
        for (int i = 0; i < inventorySources.Count; i++)
            if (string.IsNullOrEmpty(inventorySources[i])) inventorySources[i] = Guid.NewGuid().ToString("N");
    }
    public bool ReceiveCard(TravelRogueCardData card)
    {
        if (!CanReceiveCard(card)) return false;
        AddReceivedCard(card);
        return true;
    }
    public void RemoveInventoryAt(int index)
    {
        NormalizeInventorySources();
        if (index < 0 || index >= inventory.Count) return;
        inventory.RemoveAt(index);
        inventorySources.RemoveAt(index);
    }
    public void ReplaceInventory(int index, TravelRogueEquipmentId id)
    {
        NormalizeInventorySources();
        if (index < 0 || index >= inventory.Count) return;
        inventory[index] = id;
        inventorySources[index] = Guid.NewGuid().ToString("N");
    }
    public bool WouldMergeCard(TravelRogueCardData card)
    {
        if (card == null || cards == null || card.quality >= TravelRogueConfig.maxCardQuality) return false;
        int same = cards.Count(c => c != null && c.plant == card.plant && c.quality == card.quality);
        return same >= cardsPerUpgrade - 1;
    }

    public void RecordDamage(PlantType plant, long amount)
    {
        if (amount <= 0) return;
        if (damageReport == null) damageReport = new List<TravelRogueDamageRecord>();
        TravelRogueDamageRecord rec = null;
        for (int i = 0; i < damageReport.Count; i++)
        {
            if (damageReport[i] != null && damageReport[i].plant == plant)
            {
                rec = damageReport[i];
                break;
            }
        }
        if (rec == null)
        {
            rec = new TravelRogueDamageRecord { plant = plant, damage = 0 };
            damageReport.Add(rec);
        }
        rec.damage += amount;
        long best = -1;
        for (int i = 0; i < damageReport.Count; i++)
        {
            var d = damageReport[i];
            if (d != null && d.damage > best)
            {
                best = d.damage;
                damageLeader = d.plant;
            }
        }
    }
}

